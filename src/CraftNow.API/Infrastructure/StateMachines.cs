using CraftNow.API.Models.Enums;

namespace CraftNow.API.Infrastructure;

/// <summary>
/// M10 — single-source-of-truth state transition guards. Keeps booking, job,
/// and bid state machines honest without the service layer needing to
/// replicate the same "is this legal?" branch in three places.
///
/// The transitions tables here are intentionally conservative. When a new
/// status semantic lands (e.g. a "Rescheduled" booking state), add the edge
/// in one place instead of hunting every call site.
/// </summary>
public static class StateMachines
{
    /// <summary>
    /// Booking status transitions. Terminal states (Completed, Cancelled, Rejected)
    /// never move back. Pending can go to Accepted/Rejected/Cancelled. Accepted can
    /// go to Completed or Cancelled. Everything else is illegal.
    /// </summary>
    public static bool CanTransition(BookingStatus from, BookingStatus to) =>
        (from, to) switch
        {
            // No-op writes (same state) — allow them so an idempotent PATCH
            // doesn't spuriously fail.
            _ when from == to => true,

            (BookingStatus.Pending,  BookingStatus.Accepted)  => true,
            (BookingStatus.Pending,  BookingStatus.Rejected)  => true,
            (BookingStatus.Pending,  BookingStatus.Cancelled) => true,
            (BookingStatus.Accepted, BookingStatus.Completed) => true,
            (BookingStatus.Accepted, BookingStatus.Cancelled) => true,

            _ => false,
        };

    /// <summary>
    /// JobRequest status transitions. Open → InProgress on bid acceptance,
    /// InProgress → Completed when the customer marks done. Cancellation is
    /// allowed from Open or InProgress. Completed and Cancelled are terminal.
    /// </summary>
    public static bool CanTransition(JobRequestStatus from, JobRequestStatus to) =>
        (from, to) switch
        {
            _ when from == to => true,

            (JobRequestStatus.Open,       JobRequestStatus.InProgress) => true,
            (JobRequestStatus.Open,       JobRequestStatus.Cancelled)  => true,
            (JobRequestStatus.InProgress, JobRequestStatus.Completed)  => true,
            (JobRequestStatus.InProgress, JobRequestStatus.Cancelled)  => true,

            _ => false,
        };

    /// <summary>
    /// Bid status transitions. Pending → Accepted or Rejected. Both targets
    /// are terminal — a rejected bid cannot be revived; the craftsman has to
    /// place a new one.
    /// </summary>
    public static bool CanTransition(BidStatus from, BidStatus to) =>
        (from, to) switch
        {
            _ when from == to => true,

            (BidStatus.Pending, BidStatus.Accepted) => true,
            (BidStatus.Pending, BidStatus.Rejected) => true,

            _ => false,
        };
}
