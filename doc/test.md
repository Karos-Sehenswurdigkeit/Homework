#  Notes For Testing

Right now it inlcudes general ruls and principles to perform testing. For specific testing code, this documentation may or may not include the instructions

+  Target `Osmos.Core` ***Only***
+  When test with random number (for example, the generation process of enemy orbs), use fixed seed
+  Floats compare with tolerance, which means avoid `==` for floats comparison
+  Every bug fix gets a regression test first, that is, to keep the previous functionalities working at first
+  Use real services where they are pure. To expand this, we consider functions or methods that fulfill these two requirements: the result depends ***only*** on its arguments, and has ***no*** side effects

Notes: here is an example provided by LLM (DeepSeek 4.1 flash):
```csharp
var a = TestOrbBuilder.Player(pos: new(0, 0), vel: new(1, 0), mass: 4f);
var b = TestOrbBuilder.Enemy(pos: new(0.1f, 0), vel: new(-1, 0), mass: 1f);
var events = new MomentumAbsorptionResolver().Resolve(new List<Orb> { a, b }, cfg);
```
One possible practice is to write the assertion beside the real implementation, as comments
```csharp
public interface ICollisionResolver {
    public Resolve(Orb largeOrb, Orb smallOrb) // Or the real implementation
    {
        /*
         * Assertion:
         * The larger Orb should survive, and the smaller orb should be vanished
         */
    }
}
```
