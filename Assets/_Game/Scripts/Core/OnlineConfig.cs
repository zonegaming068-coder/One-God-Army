namespace OneGodArmy
{
    /// <summary>
    /// Where player accounts live: a Supabase project set up with Tools/supabase_accounts.sql.
    /// Url is the project's URL (https://xxxx.supabase.co) and Key its public "anon" / "publishable" key, which is meant
    /// to ship inside the game. Leave both empty to play without accounts.
    /// </summary>
    public static class OnlineConfig
    {
        public static string Url = "https://zfbmiucvuojiibsiscjd.supabase.co";
        public static string Key = "sb_publishable_wDHQaWFe4y23Go5Y0tWXdA_PesYedqa";

        /// <summary>The privacy policy page (the stores need it, and the game links to it from Settings).</summary>
        public const string PrivacyUrl = "https://privacy-policy-psi-ten.vercel.app";
    }
}
