using System.Runtime.Versioning;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.Common.Paths;

[SingletonService(typeof(ILaneforgeDirectories))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsLaneforgeDirectories() : LaneforgeDirectories(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
