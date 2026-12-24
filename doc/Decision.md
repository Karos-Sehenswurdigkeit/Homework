|  Content  |  Temporary Default  |  Note  |
|:----------|---------------------|--------|
|  **Coordinate System**  |  Sun at (0,0), horizontal axis as X axis, growing from left to right; Vertical axis as Y axis, growing from bottom to top  |  The actual variable/field store X value first, then Y  |
|  **Numberic Type**  |  Use System.Numerics.Vector2 for data envolving posision, namely PositionXY and VelocityXY  |  |
|  **Orb ID**  |  `int` assigned by `OrbFactory`  |  Should be deterministic  |
|  **Mass and Radius**  |  Both are `float`. Model each orb as a two-dimensional disk with mass `m = Density * π * r²`, so `Radius = MathF.Sqrt(Mass / (Density * MathF.PI))`.  |  Radius is derived from mass and density; use the same formula for split, absorption and collision geometry.  |
|  **IsStatic**  |  Set this to `true` if and only if the Orb is the SUN  |  Could use `init` as setter to make it immutable, i.e. unable to be modified  |
|  **Built in methods Inside class Orb**  |  Including mass increase/decrease/set  |  |
|  **SplitService**  |  handle portion and velocity changes  |  The portion splits should create new enemy Orb, and their velocity should be set to rather high value  |
|  **Orb Factory**  |  Create a specific kind of Orb with given data  |  |
