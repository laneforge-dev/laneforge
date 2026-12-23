using Laneforge.App.Abstraction.Blobs;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.App.Abstraction.Media;
using Laneforge.App.Attachments.Sweep;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Persistence.Operations;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Common.Abstraction.Memory;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Laneforge.App.IntegrationTests.Support;

internal static class HarnessBuilderExtensions
{
    public static AppHarnessBuilder WithoutAttachmentSweepJob(this AppHarnessBuilder builder) =>
        builder.WithServices(services =>
        {
            var job = services.Single(service => service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(AttachmentSweepJob));
            services.Remove(job);
        });

    public static AppHarnessBuilder WithoutUsageLimitsRefreshJob(this AppHarnessBuilder builder) =>
        builder.WithServices(services =>
        {
            var job = services.Single(service => service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(UsageLimitsRefreshJob));
            services.Remove(job);
        });

    public static AppHarnessBuilder WithoutOperationRecoveryJob(this AppHarnessBuilder builder) =>
        builder.WithServices(services =>
        {
            var job = services.Single(service => service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(OperationRecoveryJob));
            services.Remove(job);
        });

    public static AppHarnessBuilder WithoutRadarRefreshJob(this AppHarnessBuilder builder) =>
        builder.WithServices(services =>
        {
            var job = services.Single(service => service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(RadarRefreshJob));
            services.Remove(job);
        });

    public static AppHarnessBuilder WithUiConnection(this AppHarnessBuilder builder, UiConnection connection) =>
        builder.WithServices(services =>
        {
            services.RemoveAll<IClientEventStream>();
            services.AddSingleton<IClientEventStream>(provider => new UiConnectedClientEventStream(provider.GetRequiredService<ClientEventStream>(), connection));
        });

    public static AppHarnessBuilder WithBufferPool(this AppHarnessBuilder builder, IBufferPool pool) =>
        builder.WithServices(services =>
        {
            services.RemoveAll<IBufferPool>();
            services.AddSingleton(pool);
        });

    public static AppHarnessBuilder WithBlobStore(this AppHarnessBuilder builder, IBlobStore blobs) =>
        builder.WithServices(services =>
        {
            services.RemoveAll<IBlobStore>();
            services.AddSingleton(blobs);
        });

    public static AppHarnessBuilder WithFileLauncher(this AppHarnessBuilder builder, IFileLauncher launcher) =>
        builder.WithServices(services =>
        {
            services.RemoveAll<IFileLauncher>();
            services.AddSingleton(launcher);
        });
}
