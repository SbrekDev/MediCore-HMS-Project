namespace MediCore.Domain.Enums;

public enum AppointmentStatus
{
    Confirmed,
    Cancelled,
    Completed,
    NoShow,
    PatientLate,
    DoctorLate,
    BeingAttended
}

public static class AppointmentStatusExtensions
{
    /// <summary>
    /// Terminal states are done. A non-terminal appointment still occupies its slot and can
    /// still transition to another state.
    /// </summary>
    public static bool IsTerminal(this AppointmentStatus status) =>
        status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow;
}
