-- What the admin panel may do in the database. Applied by install.sh after every schema update.
-- Someone who takes over the panel still cannot touch platform reservations or erase the history.
revoke all on all tables in schema public from "qubagarden-admin";

grant select on calendar_blocks, channel_listings, platform_closures, audit_log, media_assets,
  site_sections, site_section_revisions, site_texts, site_text_revisions, admin_accounts, admin_sessions, site_visits,
  assistant_notes, chat_messages, bookings to "qubagarden-admin";
-- Without the visitors' addresses.
grant select (id, started_at, cost) on chat_conversations to "qubagarden-admin";
grant insert on calendar_blocks, audit_log, media_assets,
  site_section_revisions, site_text_revisions, admin_accounts, admin_sessions to "qubagarden-admin";
grant update on site_sections, site_texts, assistant_notes, admin_accounts, admin_sessions to "qubagarden-admin";
-- The owner's own visits are taken out of the statistics; the panel can change nothing else about a visit.
grant update (is_owner) on site_visits to "qubagarden-admin";
grant select, insert, update on owner_addresses to "qubagarden-admin";
grant delete on calendar_blocks, admin_sessions to "qubagarden-admin";

-- The bot may add one kind of row here (bot-access.sql); the panel adds any, nobody changes or deletes.
alter table audit_log enable row level security;
drop policy if exists admin_reads_history on audit_log;
create policy admin_reads_history on audit_log for select to "qubagarden-admin" using (true);
drop policy if exists admin_adds_history on audit_log;
create policy admin_adds_history on audit_log for insert to "qubagarden-admin" with check (true);

-- The worker and the API own the table, so these rules do not limit them. source = 1 is Manual.
alter table calendar_blocks enable row level security;
drop policy if exists admin_reads_all on calendar_blocks;
create policy admin_reads_all on calendar_blocks for select to "qubagarden-admin" using (true);
drop policy if exists admin_adds_manual on calendar_blocks;
create policy admin_adds_manual on calendar_blocks for insert to "qubagarden-admin" with check (source = 1);
drop policy if exists admin_removes_manual on calendar_blocks;
create policy admin_removes_manual on calendar_blocks for delete to "qubagarden-admin" using (source = 1);
