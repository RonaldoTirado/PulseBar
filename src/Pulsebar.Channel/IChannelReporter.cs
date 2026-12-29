namespace Pulsebar.Channel;

public interface IChannelReporter
{
    void ReportRejectedRequest(RejectionReason reason);

    void ReportFailedChannel(Exception cause);

    void ReportUntrustedServer();
}
