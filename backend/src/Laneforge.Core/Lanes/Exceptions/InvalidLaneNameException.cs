using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Core.Lanes.Exceptions;

internal sealed class InvalidLaneNameException(string name)
    : Exception($"'{name}' is not a valid lane name. Use 1-64 lowercase letters, digits and dashes, starting with a letter or digit."), ILaneforgeException;
