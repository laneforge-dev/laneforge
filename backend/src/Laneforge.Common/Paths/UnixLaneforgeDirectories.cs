using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

[SingletonService(typeof(ILaneforgeDirectories))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixLaneforgeDirectories() : LaneforgeDirectories(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
