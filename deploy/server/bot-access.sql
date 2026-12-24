-- What the Telegram bot may read. It cannot change anything. Applied by install.sh after every schema update.
revoke all on all tables in schema public from "qubagarden-bot";
grant select on audit_log to "qubagarden-bot";
-- Without export_token_hash and last_error.
grant select (id, channel, unit_id, is_active, last_synced_at) on channel_listings to "qubagarden-bot";
