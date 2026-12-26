-- One God Army: weekly Endless leaderboard.
-- Run once in Supabase, after supabase_accounts.sql: SQL Editor -> New query -> paste all of this -> Run.
-- The week starts on Monday 00:00 UTC. The game only calls the functions below; players never touch the table.

create table if not exists public.oga_scores (
  week date not null,
  player_key text not null,               -- 'a' + account id, or 'p' + the game's player id (CrazyGames players)
  name text not null,
  score int not null,                     -- best Endless wave this week
  god text,
  updated_at timestamptz not null default now(),
  primary key (week, player_key)
);
create index if not exists oga_scores_week_score on public.oga_scores (week, score desc, updated_at);
alter table public.oga_scores enable row level security;
revoke all on public.oga_scores from anon, authenticated;

create or replace function public.oga_week() returns date
language sql stable as $$
  select (date_trunc('week', now() at time zone 'utc'))::date
$$;

-- Keeps the player's best wave of this week. Account players send their token; CrazyGames players send
-- their player id and CrazyGames username.
create or replace function public.oga_submit_score(p_token uuid, p_player uuid, p_name text, p_score int, p_god text)
returns boolean
language plpgsql security definer set search_path = public as $$
declare k text; n text; w date := public.oga_week();
begin
  if p_score is null or p_score < 1 or p_score > 5000 then return false; end if;
  if p_token is not null then
    select 'a' || id, name into k, n from public.oga_accounts where token = p_token;
  end if;
  if k is null then
    if p_player is null then return false; end if;
    n := left(trim(regexp_replace(coalesce(p_name, ''), '[^A-Za-z0-9_. -]', '', 'g')), 24);
    if length(n) < 2 then return false; end if;
    k := 'p' || p_player::text;
  end if;
  insert into public.oga_scores as s (week, player_key, name, score, god)
  values (w, k, n, p_score, left(p_god, 16))
  on conflict (week, player_key) do update
    set name = excluded.name,
        god = case when excluded.score > s.score then excluded.god else s.god end,
        updated_at = case when excluded.score > s.score then now() else s.updated_at end,
        score = greatest(s.score, excluded.score);
  return true;
end $$;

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

-- Deleting an account also removes its leaderboard entries.
create or replace function public.oga_delete(p_token uuid) returns boolean
language plpgsql security definer set search_path = public as $$
declare a bigint;
begin
  delete from public.oga_accounts where token = p_token returning id into a;
  if a is null then return false; end if;
  delete from public.oga_scores where player_key = 'a' || a;
  return true;
end $$;

grant execute on function public.oga_submit_score(uuid, uuid, text, int, text), public.oga_leaderboard(uuid, uuid),
  public.oga_delete(uuid) to anon, authenticated;
