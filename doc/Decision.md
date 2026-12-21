|  Content  |  Temporary Default  |  Note  |
|:----------|---------------------|--------|
|  **Coordinate System**  |  Sun at (0,0), horizontal axis as X axis, growing from left to right; Vertical axis as Y axis, growing from bottom to top  |  The actual variable/field store X value first, then Y  |
|  **Numberic Type**  |  Use System.Numerics.Vector2 for data envolving posision, namely PositionXY and VelocityXY  |  |
|  **Orb ID**  |  `int` assigned by `OrbFactory`  |  Should be deterministic  |
|  **Mass and Radius**  |  Both are `float`, radius should in sync with mass, one proposed way is to set the setter/getter of radius to be Math.Pow(x, 1/3)  |  |
|  **IsStatic**  |  Set this to `true` if and only if the Orb is the SUN  |  Could use `init` as setter to make it immutable, i.e. unable to be modified  |
|  **Built in methods Inside class Orb**  |  Including mass increase/decrease/set  |  |
|  **SplitService**  |  handle portion and velocity changes  |  The portion splits should create new enemy Orb, and their velocity should be set to rather high value  |
|  **Orb Factory**  |  Create a specific kind of Orb with given data  |  |
