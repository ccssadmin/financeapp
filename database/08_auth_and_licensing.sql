-- Authentication (app_users) and Trial/License Management (app_license)

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TABLE IF NOT EXISTS app_users (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    username VARCHAR(80) NOT NULL UNIQUE,
    full_name VARCHAR(150) NOT NULL,
    role VARCHAR(30) NOT NULL DEFAULT 'ADMIN',
    password_hash VARCHAR(256) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    last_login_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DROP TRIGGER IF EXISTS trg_app_users_updated_at ON app_users;
CREATE TRIGGER trg_app_users_updated_at
    BEFORE UPDATE ON app_users
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

CREATE TABLE IF NOT EXISTS app_license (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    installation_id VARCHAR(64) NOT NULL UNIQUE,
    trial_days INTEGER NOT NULL DEFAULT 15 CHECK (trial_days IN (15, 30)),
    trial_started_at DATE NOT NULL,
    trial_ends_at DATE NOT NULL,
    license_status VARCHAR(20) NOT NULL DEFAULT 'TRIAL' CHECK (license_status IN ('TRIAL', 'LICENSED', 'EXPIRED')),
    license_key TEXT NULL,
    licensed_to VARCHAR(150) NULL,
    license_issued_at DATE NULL,
    license_expires_at DATE NULL,
    last_verified_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DROP TRIGGER IF EXISTS trg_app_license_updated_at ON app_license;
CREATE TRIGGER trg_app_license_updated_at
    BEFORE UPDATE ON app_license
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();
