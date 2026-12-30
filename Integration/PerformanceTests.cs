using Xunit;
namespace Motif.Integration;

public class PerformanceTests
{
    [Fact] public void FollowRequiresSameActorFreshDataAndOwnedSpeed() => Plugin.AudienceContract();
    [Fact] public void PhaseCorrectionNeedsTwoDistinctConsistentSamples() => Plugin.PhaseContract();
    [Fact] public void FailedCommandsAndManualChangesHaveDifferentPolicies() => Plugin.ConfirmationContract();
    [Fact] public void RejoinIsBoundedAndSeekPreservesRemainingTime() => Plugin.RejoinContract();
    [Fact] public void StartupGraceNeverRetriesACancelledDance() => Plugin.IdleContract();
    [Fact] public void StandingIdleChangesPreserveTheFirstCue() => Plugin.StandingStartContract();
    [Fact] public void ConfirmedShortEmotesCanFinishBeforeTheNextCue() => Plugin.ShortEmoteContract();
    [Fact] public void DeclinedTransitionSurvivesIdleButHonorsManualChanges() => Plugin.RetryIdleContract();
    [Fact] public void SilentRehearsalSeekPreservesPauseAndConflict() => Plugin.SeekContract();
    [Fact] public void FollowerRejectsReplayAndClampsPlayback() => Plugin.BeatContract();
    [Fact] public void PausedSeeksAndExpiredCuesRespectBoundaries() => Plugin.BoundaryContract();
    [Fact] public void EndedAndFailedRoomsClearViewerState() => Plugin.DisconnectContract();
}
