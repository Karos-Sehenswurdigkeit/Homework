# Game.Core.Interaction 模块说明

在 `Game.Core/Interaction/` 中，原有文件只包含**接口定义（契约）**和**纯几何工具类**；新增的 3 个类分别是这三个接口的具体实现（对应 **Strategy / 服务解耦**模式），使 `GameWorld` 只依赖接口调用，便于后续替换物理策略和编写独立单元测试。

![Game.Core.Interaction 类与接口关系图](./interaction.svg)

---

## 1. 新类与原接口的关系

```mermaid
classDiagram
    class ICollisionResolver {
        <<interface>>
        +Resolve(orbs, config) IReadOnlyList~AbsorptionEvent~
    }
    class IBoundaryRule {
        <<interface>>
        +Apply(orbs, universeRadius) IReadOnlyList~BoundaryEvent~
    }
    class ISplitService {
        <<interface>>
        +TrySplit(player, worldDirection, config) SplitResult
    }
    class Geometry {
        <<static utility>>
        +DistanceSquared(a, b) float
        +IsOverlapping(a, b) bool
        +IsOutside(orb, universeRadius) bool
        +TryNormalize(value, epsilon, out unit) bool
    }
    class IOrbFactory {
        <<interface (Game.Core.Game)>>
        +CreateEnemy(config, pos, vel, mass) Orb
    }

    class MomentumAbsorptionResolver
    class BoundaryAbsorber
    class SplitService {
        -IOrbFactory _factory
    }

    MomentumAbsorptionResolver ..|> ICollisionResolver : 实现
    BoundaryAbsorber ..|> IBoundaryRule : 实现
    SplitService ..|> ISplitService : 实现

    MomentumAbsorptionResolver ..> Geometry : 调用 IsOverlapping
    BoundaryAbsorber ..> Geometry : 调用 IsOutside
    SplitService ..> Geometry : 调用 TryNormalize
    SplitService --> IOrbFactory : 构造注入，创建新敌球
```

| 原接口（定义“做什么”） | 新实现类（定义“怎么做”） | 依赖的原有组件 | 设计职责边界 |
| --- | --- | --- | --- |
| [ICollisionResolver.cs](../../Game.Core/Interaction/ICollisionResolver.cs) | [MomentumAbsorptionResolver.cs](../../Game.Core/Interaction/MomentumAbsorptionResolver.cs) | [Geometry.cs](../../Game.Core/Interaction/Geometry.cs) | 只负责检测重叠、更新质量与速度、标记 `IsRemoved`、返回 `AbsorptionEvent`；**不删列表项、不发事件** |
| [IBoundaryRule.cs](../../Game.Core/Interaction/IBoundaryRule.cs) | [BoundaryAbsorber.cs](../../Game.Core/Interaction/BoundaryAbsorber.cs) | [Geometry.cs](../../Game.Core/Interaction/Geometry.cs) | 只负责判定出界、标记 `IsRemoved`、返回 `BoundaryEvent`；**不删列表项、不改 `GameStatus`** |
| [ISplitService.cs](../../Game.Core/Interaction/ISplitService.cs) | [SplitService.cs](../../Game.Core/Interaction/SplitService.cs) | [Geometry.cs](../../Game.Core/Interaction/Geometry.cs)、[IOrbFactory.cs](../../Game.Core/Game/IOrbFactory.cs) | 只负责校验与计算分裂结果并返回 `SplitResult`；**不修改原 `player`、不把新敌球加入世界**（由 `GameWorld` 统一应用） |

> 这样拆分把**核心交互规则**和**游戏循环/状态管理**解耦。后续若需要新增渐进吸收策略或不同边界规则（例如反弹边界），只需再实现对应接口，无需修改 `GameWorld` 或 WPF UI 层。

---

## 2. 每个新类中各函数的功能

### A. [MomentumAbsorptionResolver.cs](../../Game.Core/Interaction/MomentumAbsorptionResolver.cs)

1. **`public IReadOnlyList<AbsorptionEvent> Resolve(IList<Orb> orbs, GameConfig config)`**
   - 对外入口（实现 `ICollisionResolver.Resolve`）。
   - 做空参校验后，使用双重循环（`i` 与 `j = i + 1`）两两检查球体。
   - 跳过已标记 `IsRemoved` 的球和同一 `Id` 的球；调用 `Geometry.IsOverlapping(first, second)` 判断是否相切或重叠。
   - 重叠时调用 `TrySelectPair` 判定吸收方与被吸收方，再调用 `Absorb` 执行吸收并记录 `AbsorptionEvent(absorber.Id, absorbed.Id)`。
   - 若外层 `first` 在本次碰撞中被吸收（`first.IsRemoved`），立即 `break` 内层循环，防止已被吸收的球继续参与后续碰撞。

2. **`private static bool TrySelectPair(Orb first, Orb second, out Orb? absorber, out Orb? absorbed)`**
   - 决定两球相撞时“谁吸谁”。
   - 判定优先级：
     1. 两球均为静态（如两个太阳）→ 返回 `false`，互不吸收。
     2. 仅一方为静态（太阳）→ 静态方作为 `absorber`。
     3. 质量差超过 `MassEpsilon = 1e-5f` → 质量大者吸收质量小者。
     4. 质量在容差内相等 → 较小 `Id` 吸收较大 `Id`（确定性规则，与列表顺序无关）。

3. **`private static void Absorb(Orb absorber, Orb absorbed)`**
   - 执行单次即时吸收的物理更新。
   - 若 `absorber` 非静态且总质量 `> 0`，按动量守恒更新速度：
     $$\vec{v}_{\text{new}} = \frac{m_1 \vec{v}_1 + m_2 \vec{v}_2}{m_1 + m_2}$$
     （太阳因 `IsStatic == true`，速度保持零，始终静止。）
   - 调用 `absorber.IncreaseMass(absorbedMass)` 累加质量。
   - 调用 `absorbed.MarkRemoved()` 标记被吸收球体待清理。

---

### B. [BoundaryAbsorber.cs](../../Game.Core/Interaction/BoundaryAbsorber.cs)

1. **`public IReadOnlyList<BoundaryEvent> Apply(IList<Orb> orbs, float universeRadius)`**
   - 对外入口（实现 `IBoundaryRule.Apply`）。
   - 校验 `orbs` 非空且 `universeRadius` 为有限正数（否则抛 `ArgumentOutOfRangeException`）。
   - 遍历所有球体：跳过已移除（`IsRemoved`）或静态球（`IsStatic`，太阳豁免）。
   - 调用 `Geometry.IsOutside(orb, universeRadius)` 判断 `|Position| + Radius >= universeRadius`（相切也算越界）。
   - 对越界球体调用 `orb.MarkRemoved()`，并记录 `BoundaryEvent(orb.Id, orb.Kind)` 返回给调用方。

---

### C. [SplitService.cs](../../Game.Core/Interaction/SplitService.cs)

1. **`public SplitService(IOrbFactory factory)`**
   - 构造函数，通过依赖注入保存 `_factory`（`IOrbFactory`），用于在分裂成功后统一创建带确定性 `Id` 的新 `Enemy` 球体。
   - 若 `factory` 为 `null` 抛 `ArgumentNullException`。

2. **`public SplitResult TrySplit(Orb player, Vector2 worldDirection, GameConfig config)`**
   - 对外入口（实现 `ISplitService.TrySplit`）。
   - **前置校验**（任一失败直接返回 `SplitResult.Fail(reason)`，且**不调用工厂**，避免浪费确定性 `Id`）：
     - `player` 未被移除、非静态且 `Kind == OrbKind.Player`。
     - `worldDirection` 有限，且经 `Geometry.TryNormalize` 可单位化（长度大于 `1e-6f`）。
     - `config.SplitFraction` 在 `(0, 0.5)` 内、`SplitEjectionSpeed` 为有限正数。
     - 喷出质量 `ejectedMass = player.Mass * SplitFraction >= Orb.MinMass`，剩余质量 `newPlayerMass >= SplitMinPlayerMass` 且 `>= Orb.MinMass`。
   - **位置与动量计算**：
     - 通过 `ComputeRadius` 计算分裂后的玩家半径与新敌球半径，把新敌球放在 `newPlayerRadius + ejectedRadius + spawnGap` 处（`spawnGap = max(0.1f, (r_p + r_e) * 0.05f)`），防止下一帧立刻与玩家重叠自吸收。
     - 按 `GameConfig.cs` 约定公式计算：
       - 新敌球速度：$\vec{v}_e = \vec{v}_{\text{old}} + u\,\vec{d}$
       - 玩家反冲速度：$\vec{v}_p = \vec{v}_{\text{old}} - u\,\frac{m_e}{m_p}\,\vec{d}$
     - 确认计算出的位置和两个速度均为有限值。
   - **创建并返回结果**：调用 `_factory.CreateEnemy(config, spawnPosition, enemyVelocity, ejectedMass)`，返回 `SplitResult.Ok(newEnemy, newPlayerMass, newPlayerVelocity)`；**全程不修改 `player` 本身**。

3. **`private static float ComputeRadius(float mass, float density)`**
   - 按与 [Orb.cs](../../Game.Core/Models/Orb.cs) `Radius` 属性一致的二维圆盘公式计算半径：
     $$r = \sqrt{\frac{m}{\rho \pi}}$$
   - 保证分裂出生间距的计算口径和碰撞检测口径完全统一。
