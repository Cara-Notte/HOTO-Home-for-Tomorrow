using TMPro;
using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        TextMeshProUGUI endTitle, endBody, endChapter;
        UnityEngine.UI.Image endingIllustration;
        readonly TextMeshProUGUI[] endingStats = new TextMeshProUGUI[7];

        void BuildEnding()
        {
            ending = Screen("CampaignEnding", 1);
            WhenShown(ending, FillEnding);
        }

        void FillEnding()
        {
            MenuBackdrop(ending, .65f);
            var (left, right) = OpenBook(ending, "EndingCard");
            endChapter = Chapter(left, "");
            endTitle = PageLine(left, "EndingTitle", "", 30, 48, 33, JournalInk);
            var mat = Rect("EndingArtwork", left);
            TopRect(mat, 0, 103, PageWidth, 212);
            endingIllustration = AlbumPicture(mat, "EndingIllustration", "Ending/victory_boy", 0, 376, 212);
            endBody = PageLine(left, "EndingStory", HotoText.VictoryBody, 330, 48, 18, JournalInk);
            Chapter(right, "HOUSEHOLD JOURNAL");
            var record = Rect("CampaignRecord", right);
            TopRect(record, 0, 30, PageWidth, 330);
            PageLine(record, "RecordTitle", "Final stats", 0, 48, 33, JournalInk);
            string[] labels = { "Score", "Day reached", "Coins", "Home", "Mom", "Coins earned", "Coins spent" };
            for (int i = 0; i < labels.Length; i++)
            {
                var line = Rect(labels[i].Replace(" ", "") + "Stat", record);
                TopRect(line, 24, 60 + i * 39, 348, 39);
                TopRect(Box("Rule", line, JournalRule), 0, 38, 348, 1);
                Label("StatLabel", line, labels[i], 18, JournalMuted, TextAlignmentOptions.MidlineLeft, 0, 0, 132, 38);
                var value = Label("StatValue", line, "", i == 0 ? 24 : 19, Ink, TextAlignmentOptions.MidlineRight, 136, 0, 212, 38);
                value.fontStyle = FontStyles.Bold;
                endingStats[i] = value;
            }
            PageButton(left, "EndingNewGameButton", HotoText.NewGame, 396, game.NewGame, true);
            PageButton(right, "EndingMainMenuButton", HotoText.MainMenu, 396, game.MainMenu);
        }

        void RefreshEnding()
        {
            bool victory = game.Mode == GameMode.Victory;
            var state = game.State;
            endChapter.text = "FINAL CHAPTER - " + state.difficulty.ToString().ToUpperInvariant();
            endTitle.text = victory ? HotoText.VictoryTitle : HotoText.DefeatTitle;
            endTitle.color = victory ? Ink : Coral;
            endingIllustration.sprite = ProceduralArt.Art(game.EndingArt);
            endBody.gameObject.SetActive(victory);
            endingStats[0].text = state.score.ToString("N0");
            endingStats[1].text = state.Day.ToString("N0");
            endingStats[2].text = state.money.ToString("N0");
            endingStats[3].text = HotoText.HouseCondition(state.houseLevel);
            endingStats[4].text = state.cured ? "Recovered" : "Care needed";
            endingStats[5].text = state.moneyEarned.ToString("N0");
            endingStats[6].text = state.moneySpent.ToString("N0");
        }
    }
}
