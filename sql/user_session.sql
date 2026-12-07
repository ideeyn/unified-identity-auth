CREATE TABLE dbo.user_session (
    session_key     VARCHAR(40)   NOT NULL
        CONSTRAINT DF_user_session_key DEFAULT ('session-' + LOWER(REPLACE(NEWID(), '-', ''))),
    user_uid        VARCHAR(37)   NOT NULL,
    device_platform VARCHAR(20)   NULL,
    firebase_token  VARCHAR(500)  NULL,
    revoked_at      DATETIME2(3)  NULL,
    -- other session data: device_id, device_model, ip_address, user_agent, created_at, last_active_at, revoked_by

    CONSTRAINT PK_user_session PRIMARY KEY CLUSTERED (session_key)
);

CREATE NONCLUSTERED INDEX NCI_user_session_active
    ON dbo.user_session (user_uid)
    WHERE revoked_at IS NULL;
