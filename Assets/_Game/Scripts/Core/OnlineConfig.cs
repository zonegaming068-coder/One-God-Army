namespace OneGodArmy
{
    /// <summary>
    /// Where player accounts live: a Supabase project set up with Tools/supabase_accounts.sql.
    /// Url is the project's URL (https://xxxx.supabase.co) and Key its public "anon" / "publishable" key, which is meant
    /// to ship inside the game. Leave both empty to play without accounts.
    /// </summary>
    public static class OnlineConfig
    {
        public static string Url = "";
        public static string Key = "";
    }
}
