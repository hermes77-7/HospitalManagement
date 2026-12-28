using Hospital_Management_System.Data.Administration;
using Hospital_Management_System.Services.Administration;
using Xunit;

namespace HospitalManagement.Tests;

public class ScheduleRulesTests
{
    [Fact]
    public void WorkingPeriodRejectsReversedTimes()
    {
        var period = new Availability { StartTime = new(17, 0), EndTime = new(9, 0) };

        Assert.False(ScheduleRules.IsValid(period));
    }

    [Fact]
    public void WorkingPeriodsOverlapOnlyWhenTheyShareDoctorDayAndTime()
    {
        var first = new Availability { DoctorId = 1, Day = DayOfWeek.Monday, StartTime = new(9, 0), EndTime = new(12, 0) };
        var second = new Availability { DoctorId = 1, Day = DayOfWeek.Monday, StartTime = new(11, 0), EndTime = new(14, 0) };

        Assert.True(ScheduleRules.Overlaps(first, second));
        second.StartTime = new(12, 0);
        Assert.False(ScheduleRules.Overlaps(first, second));
    }

    [Fact]
    public void LeaveRejectsReturnBeforeFirstDay()
    {
        var leave = new DoctorLeave { StartDate = new(2027, 1, 5), EndDate = new(2027, 1, 4) };

        Assert.False(ScheduleRules.IsValid(leave));
    }
}
