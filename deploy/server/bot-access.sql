-- What the Telegram bot may do. It reads, and the only thing it can write is that an address was unblocked. Applied by install.sh after every schema update.
revoke all on all tables in schema public from "qubagarden-bot";
grant select, insert on audit_log to "qubagarden-bot";
alter table audit_log enable row level security;
drop policy if exists bot_reads_history on audit_log;
create policy bot_reads_history on audit_log for select to "qubagarden-bot" using (true);
drop policy if exists bot_unblocks_address on audit_log;
create policy bot_unblocks_address on audit_log for insert to "qubagarden-bot"
  with check (action = 'admin.address_unblocked' and actor = 'telegram');
-- Without the visitors' addresses.
grant select (id, started_at, day, country, is_new_person, is_owner, seconds, actions, steps) on site_visits to "qubagarden-bot";
-- How many chats and what they cost: without what was written and by whom.
grant select (id, started_at, cost) on chat_conversations to "qubagarden-bot";
-- Without export_token_hash and last_error.
grant select (id, channel, unit_id, is_active, last_synced_at) on channel_listings to "qubagarden-bot";
