namespace BattleGame.UnityView
{
    /// <summary>
    /// The pages of the in-game Manual. Today every page reads its title and body from the string table (keys manual.pN.title and
    /// manual.pN.body), with the old How-to-play text as the placeholder body. When the rules-generated content lands
    /// (docs/design/manual-content.md, Core RulesReference, docs/design/manual-tables.json) only this class changes: Count, Title and Body.
    /// A body may use the same rich-text tags as the rest of the UI (b, i), and a blank line starts a new paragraph.
    /// </summary>
    public static class ManualContent
    {
        static readonly string[] TitleKeys =
        {
            "manual.p1.title", "manual.p2.title", "manual.p3.title", "manual.p4.title",
            "manual.p5.title", "manual.p6.title", "manual.p7.title", "manual.p8.title",
        };

        static readonly string[] BodyKeys =
        {
            "manual.p1.body", "manual.p2.body", "manual.p3.body", "manual.p4.body",
            "manual.p5.body", "manual.p6.body", "manual.p7.body", "manual.p8.body",
        };

        public static int Count => TitleKeys.Length;
        public static string Title(int page) => S.T(TitleKeys[page]);
        public static string Body(int page) => S.T(BodyKeys[page]);
    }
}
