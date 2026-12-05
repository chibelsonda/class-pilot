namespace ClassPilot.Api.Common.Constants;

public static class SchedulingDurationRules
{
    public const string SupportedMeetingDurationMessage =
        "Meeting duration must be 45 or 60 minutes.";

    public static bool IsSupportedMeetingDuration(int minutes) => minutes is 45 or 60;
}
