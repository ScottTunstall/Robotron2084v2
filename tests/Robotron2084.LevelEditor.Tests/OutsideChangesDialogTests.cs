using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>The dialog about files that another program changed lists them, and does nothing unless it is told to.</summary>
public sealed class OutsideChangesDialogTests
{
    [Theory]
    [InlineData("ReloadButton", OutsideChangesAnswer.Reload)]
    [InlineData("OverwriteButton", OutsideChangesAnswer.Overwrite)]
    [InlineData("CancelButton", OutsideChangesAnswer.Cancel)]
    public void EachButton_GivesItsOwnAnswer(string buttonName, OutsideChangesAnswer answer)
    {
        Assert.Equal(answer, GetAnswer(outsideChangesDialog => Press((Button)outsideChangesDialog.FindName(buttonName))));
    }

    [Fact]
    public void ClosingTheDialog_ChangesNothing()
    {
        Assert.Equal(OutsideChangesAnswer.Cancel, GetAnswer(outsideChangesDialog => outsideChangesDialog.Close()));
    }

    [Fact]
    public void TheReturnKey_ChangesNothing()
    {
        WindowThread.Run(() =>
        {
            var outsideChangesDialog = new OutsideChangesDialog([]);
            Assert.True(outsideChangesDialog.CancelButton.IsDefault);
            Assert.False(outsideChangesDialog.ReloadButton.IsDefault || outsideChangesDialog.OverwriteButton.IsDefault);
        });
    }

    /// <summary>Shows the dialog off the screen, ends it, and gets what was chosen.</summary>
    private static OutsideChangesAnswer GetAnswer(Action<OutsideChangesDialog> end)
    {
        var answer = (OutsideChangesAnswer)(-1);
        WindowThread.Run(() =>
        {
            var outsideChangesDialog = new OutsideChangesDialog(["one.json", "two.json"])
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -10000
            };
            Assert.Equal(["one.json", "two.json"], outsideChangesDialog.FileList.Items.Cast<string>());
            outsideChangesDialog.ContentRendered += (_, _) => end(outsideChangesDialog);
            outsideChangesDialog.ShowDialog();
            answer = outsideChangesDialog.Answer;
        });
        return answer;
    }

    private static void Press(Button button)
    {
        ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
    }
}
