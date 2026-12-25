-- One God Army: player accounts with unique names.
-- Run once in Supabase: SQL Editor -> New query -> paste all of this -> Run.
-- Players never touch the table directly (row level security with no policies);
-- the game only calls the functions below with the public anon key.

create extension if not exists pgcrypto with schema extensions;

create table if not exists public.oga_accounts (
  id bigint generated always as identity primary key,
  name text not null,
  name_key text not null unique,            -- lower-case name: "Zeus" and "zeus" are the same name
  pass_hash text not null,                  -- bcrypt, never the password itself
  token uuid not null default gen_random_uuid() unique,
  save_data text,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);
alter table public.oga_accounts enable row level security;
revoke all on public.oga_accounts from anon, authenticated;

-- 3-16 letters, digits or _
create or replace function public.oga_name_ok(p_name text) returns boolean
language sql immutable as $$
  select coalesce(p_name ~ '^[A-Za-z0-9_]{3,16}$', false)
$$;

create or replace function public.oga_name_free(p_name text) returns boolean
language sql stable security definer set search_path = public as $$
  select not exists (select 1 from public.oga_accounts where name_key = lower(p_name))
$$;

create or replace function public.oga_register(p_name text, p_pass text) returns json
language plpgsql security definer set search_path = public, extensions as $$
declare t uuid;
begin
  if not public.oga_name_ok(p_name) then raise exception 'bad_name'; end if;
  if p_pass is null or length(p_pass) < 6 then raise exception 'bad_password'; end if;
  begin
    insert into public.oga_accounts (name, name_key, pass_hash)
    values (p_name, lower(p_name), extensions.crypt(p_pass, extensions.gen_salt('bf')))
    returning token into t;
  exception when unique_violation then
    raise exception 'name_taken';
  end;
  return json_build_object('token', t, 'name', p_name);
end $$;

create or replace function public.oga_login(p_name text, p_pass text) returns json
language plpgsql security definer set search_path = public, extensions as $$
declare a public.oga_accounts%rowtype;
begin
  select * into a from public.oga_accounts where name_key = lower(p_name);
  if not found or a.pass_hash <> extensions.crypt(p_pass, a.pass_hash) then
    raise exception 'wrong_login';
  end if;
  return json_build_object('token', a.token, 'name', a.name, 'save', a.save_data);
end $$;

create or replace function public.oga_load(p_token uuid) returns json
language sql stable security definer set search_path = public as $$
  select json_build_object('token', token, 'name', name, 'save', save_data)
  from public.oga_accounts where token = p_token
$$;

create or replace function public.oga_store(p_token uuid, p_save text) returns boolean
language plpgsql security definer set search_path = public as $$
begin
  if p_save is null or length(p_save) > 1000000 then return false; end if;
  update public.oga_accounts set save_data = p_save, updated_at = now() where token = p_token;
  return found;
end $$;

-- Deletes the account for good (the player's own choice, from the game's profile). Stores require this.
create or replace function public.oga_delete(p_token uuid) returns boolean
language plpgsql security definer set search_path = public as $$
begin
  delete from public.oga_accounts where token = p_token;
  return found;
end $$;

revoke execute on function public.oga_name_ok(text) from public;
grant execute on function public.oga_name_free(text), public.oga_register(text, text), public.oga_login(text, text),
  public.oga_load(uuid), public.oga_store(uuid, text), public.oga_delete(uuid) to anon, authenticated;
