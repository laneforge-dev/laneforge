using Mediator;

namespace Laneforge.App.Abstraction.Live;

public interface ILiveCommand<out TResult> : ICommand<TResult>;
