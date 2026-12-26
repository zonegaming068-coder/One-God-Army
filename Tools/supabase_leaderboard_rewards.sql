-- One God Army: update for leaderboard rewards (adds last week's place to the leaderboard answer).
-- Run once in Supabase: SQL Editor -> New query -> paste all of this -> Run.

-- This week's top 100, the player's own place, seconds until the week ends, and the player's place last week
-- (the top 10 of last week get a reward in the game).
create or replace function public.oga_leaderboard(p_token uuid, p_player uuid) returns json
language plpgsql stable security definer set search_path = public as $$
declare w date := public.oga_week(); k text; me json; last json; top json; total int;
begin
  if p_token is not null then select 'a' || id into k from public.oga_accounts where token = p_token; end if;
  if k is null and p_player is not null then k := 'p' || p_player::text; end if;
  select coalesce(json_agg(json_build_object('name', t.name, 'score', t.score, 'god', t.god, 'mine', t.player_key = k)
                           order by t.score desc, t.updated_at), '[]'::json)
    into top
    from (select * from public.oga_scores where week = w order by score desc, updated_at limit 100) t;
  select json_build_object('score', s.score,
           'rank', 1 + (select count(*) from public.oga_scores o
                        where o.week = w and (o.score > s.score or (o.score = s.score and o.updated_at < s.updated_at))))
    into me
    from public.oga_scores s where s.week = w and s.player_key = k;
  select json_build_object('week', (w - 7)::text, 'score', s.score,
           'rank', 1 + (select count(*) from public.oga_scores o
                        where o.week = w - 7 and (o.score > s.score or (o.score = s.score and o.updated_at < s.updated_at))))
    into last
    from public.oga_scores s where s.week = w - 7 and s.player_key = k;
  select count(*) into total from public.oga_scores where week = w;
  return json_build_object(
    'ends_in', extract(epoch from (((w + 7)::timestamp at time zone 'utc') - now()))::int,
    'players', total, 'top', top, 'me', me, 'last', last);
end $$;

grant execute on function public.oga_leaderboard(uuid, uuid) to anon, authenticated;
