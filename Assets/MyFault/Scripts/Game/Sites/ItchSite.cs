namespace MyFault
{
    /// <summary>itch.io: a plain web page without ads or accounts.</summary>
    public sealed class ItchSite : Site
    {
        public override bool InBrowser => true;
        public override bool Vibrates => false;
        public override bool CanClose => false;
        public override bool HasTestLevels => false;
    }
}
