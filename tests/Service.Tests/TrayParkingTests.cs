using Xunit;

namespace MessengerDesktop.Tests;

public class TrayParkingTests
{
    [Fact]
    public void Close_parking_hides_the_taskbar_button_and_stays_off_screen()
    {
        TrayParkingPlan plan = TrayParking.Park();

        Assert.True(plan.FormVisible);
        Assert.False(plan.ShowInTaskbar);
        Assert.False(plan.Minimized);
        Assert.True(plan.ControllerVisible);
        Assert.Equal(TrayParking.OffScreenX, plan.X);
        Assert.Equal(TrayParking.OffScreenY, plan.Y);
    }

    [Fact]
    public void Minimize_parking_keeps_the_taskbar_button_and_the_controller_visible()
    {
        TrayParkingPlan plan = TrayParking.ParkMinimized();

        Assert.True(plan.FormVisible);
        Assert.True(plan.ShowInTaskbar);
        Assert.False(plan.Minimized);
        Assert.True(plan.ControllerVisible);
        Assert.Equal(TrayParking.OffScreenX, plan.X);
        Assert.Equal(TrayParking.OffScreenY, plan.Y);
        Assert.True(plan.X < -1000);
        Assert.True(plan.Y < -1000);
    }

    [Theory]
    [InlineData(TrayParking.WmSysCommand, TrayParking.ScMinimize, true)]
    [InlineData(TrayParking.WmSysCommand, TrayParking.ScMinimize | 0x2, true)]
    [InlineData(TrayParking.WmSysCommand, 0xF030, false)]
    [InlineData(TrayParking.WmSysCommand, 0xF0200, false)]
    [InlineData(0x0111, TrayParking.ScMinimize, false)]
    public void Minimize_syscommand_is_recognized_with_the_low_nibble_masked(int message, long wParam, bool minimize)
    {
        Assert.Equal(minimize, TrayParking.IsMinimizeCommand(message, wParam));
    }
}
