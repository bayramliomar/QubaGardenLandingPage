-- What the Telegram bot may do. It reads, and it can write four things: that an address was unblocked, the owner's answer to a discount,
-- that a booking is confirmed, and the closing of its days. It cannot open days. Applied by install.sh after every schema update.
revoke all on all tables in schema public from "qubagarden-bot";
grant select, insert on audit_log to "qubagarden-bot";
alter table audit_log enable row level security;
drop policy if exists bot_reads_history on audit_log;
create policy bot_reads_history on audit_log for select to "qubagarden-bot" using (true);
drop policy if exists bot_unblocks_address on audit_log;
create policy bot_unblocks_address on audit_log for insert to "qubagarden-bot"
  with check (action in ('admin.address_unblocked', 'block.created') and actor = 'telegram');

grant select on bookings, discount_requests, platform_closures to "qubagarden-bot";
-- Only whether the days are taken: without the notes and where a booking came from.
grant select (unit_id, start_date, end_date) on calendar_blocks to "qubagarden-bot";
grant update (confirmed_at) on bookings to "qubagarden-bot";
grant update (is_accepted) on discount_requests to "qubagarden-bot";
grant insert on calendar_blocks to "qubagarden-bot";
alter table calendar_blocks enable row level security;
drop policy if exists bot_reads_all on calendar_blocks;
create policy bot_reads_all on calendar_blocks for select to "qubagarden-bot" using (true);
drop policy if exists bot_adds_booking on calendar_blocks;
create policy bot_adds_booking on calendar_blocks for insert to "qubagarden-bot" with check (source = 1 and created_by = 'telegram');
-- Without the visitors' addresses.
grant select (id, started_at, day, country, is_new_person, is_owner, seconds, actions, steps) on site_visits to "qubagarden-bot";
-- How many chats and what they cost: without what was written and by whom.
grant select (id, started_at, cost) on chat_conversations to "qubagarden-bot";
-- Without export_token_hash and last_error.
grant select (id, channel, unit_id, is_active, last_synced_at) on channel_listings to "qubagarden-bot";
