CREATE TABLE dbo.user_oauth (
    user_uid        VARCHAR(37)  NOT NULL,
    created_at      DATETIME2(3) NOT NULL CONSTRAINT DF_user_oauth_created_at DEFAULT (SYSUTCDATETIME()),
    provider_name   VARCHAR(20)  NOT NULL,
    provider_userid VARCHAR(255) COLLATE Latin1_General_BIN2 NOT NULL, -- case-sensitive external subject ID
    deleted_at      DATETIME2(3) NULL,
    -- other oauth data: email_reported, deleted_by

    CONSTRAINT PK_user_oauth PRIMARY KEY CLUSTERED (user_uid, created_at DESC)
);

CREATE UNIQUE NONCLUSTERED INDEX IX_user_oauth_provider_active
    ON dbo.user_oauth (provider_name, provider_userid)
    WHERE deleted_at IS NULL;
