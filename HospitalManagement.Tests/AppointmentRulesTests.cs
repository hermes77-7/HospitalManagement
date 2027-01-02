using System.ComponentModel.DataAnnotations;
using Hospital_Management_System.Data.Administration;
using Hospital_Management_System.Services.Appointments;
using Xunit;

namespace HospitalManagement.Tests;

public class AppointmentRulesTests
{
    private static readonly DateTime Now =
        new(2027, 1, 4, 8, 0, 0);

    // TEST 1: Reject past appointments.

    [Fact]
    public void BookingRejectsPastAppointment()
    {
        var start = Now.AddHours(-2);
        var end = start.AddMinutes(30);

        var exception = Assert.Throws<ValidationException>(() =>
            AppointmentRules.ValidateTime(
                start, end, Now));

        Assert.Equal(
            "Appointments cannot be booked in the past.",
            exception.Message);
    }

    // TEST 2: Reject doctor double booking.

    [Fact]
    public void BookingRejectsDoctorOverlap()
    {
        var exception = Assert.Throws<ValidationException>(() =>
            AppointmentRules.ValidateConflicts(
                onLeave: false,
                doctorOccupied: true,
                patientOccupied: false));

        Assert.Equal(
            "The doctor already has an appointment during this period.",
            exception.Message);
    }

    // TEST 3: Reject patient double booking.

    [Fact]
    public void BookingRejectsPatientOverlap()
    {
        var exception = Assert.Throws<ValidationException>(() =>
            AppointmentRules.ValidateConflicts(
                onLeave: false,
                doctorOccupied: false,
                patientOccupied: true));

        Assert.Equal(
            "The patient already has an appointment during this period.",
            exception.Message);
    }

    // TEST 4: Reject appointments during doctor leave.

    [Fact]
    public void BookingRejectsDoctorLeave()
    {
        var exception = Assert.Throws<ValidationException>(() =>
            AppointmentRules.ValidateConflicts(
                onLeave: true,
                doctorOccupied: false,
                patientOccupied: false));

        Assert.Equal(
            "The doctor is on leave during this period.",
            exception.Message);
    }

    // TEST 5: Accept a valid available appointment.

    [Fact]
    public void BookingAcceptsValidAvailableSlot()
    {
        var start = new DateTime(2027, 1, 4, 9, 0, 0);
        var end = start.AddMinutes(30);

        var schedules = new List<Availability>
        {
            new Availability
            {
                DoctorId = 1,
                Day = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0),
                SlotMinutes = 30
            }
        };

        var exception = Record.Exception(() =>
        {
            AppointmentRules.ValidateTime(
                start, end, Now);

            AppointmentRules.ValidateAvailability(
                1, start, end, schedules);

            AppointmentRules.ValidateConflicts(
                onLeave: false,
                doctorOccupied: false,
                patientOccupied: false);
        });

        Assert.Null(exception);
    }
}