namespace Laneforge.Git.Process;

[Flags]
internal enum GitExitCodes
{
    Zero = 1,
    One = 2,
    Two = 4,
    OneTwentyEight = 8,
    ZeroOrOne = Zero | One,
    ZeroOrTwo = Zero | Two,
    ZeroOrOneTwentyEight = Zero | OneTwentyEight
}
