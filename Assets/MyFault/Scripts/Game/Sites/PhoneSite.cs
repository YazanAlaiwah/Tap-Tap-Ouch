namespace MyFault
{
    /// <summary>The app on a phone, and the game in the Unity editor.</summary>
    public sealed class PhoneSite : Site
    {
        public override bool InBrowser => false;
        public override bool Vibrates => true;
        public override bool CanClose => true;

        // Only until the release, see TestLevels.
        public override bool HasTestLevels => true;
    }
}
