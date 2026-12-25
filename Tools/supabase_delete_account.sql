-- One God Army: lets a player delete their account (App Store and Google Play require it).
-- Run once in Supabase: SQL Editor, paste, Run.
create or replace function public.oga_delete(p_token uuid) returns boolean
language plpgsql security definer set search_path = public as $$
begin
  delete from public.oga_accounts where token = p_token;
  return found;
end $$;

grant execute on function public.oga_delete(uuid) to anon, authenticated;
