CREATE TABLE dbo.user_password (
    user_uid      VARCHAR(37)  NOT NULL,
    created_at    DATETIME2(3) NOT NULL CONSTRAINT DF_user_password_created_at DEFAULT (SYSUTCDATETIME()),
    password_hash VARCHAR(255) NOT NULL,
    deleted_at    DATETIME2(3) NULL,
    -- other audit data: deleted_by

    CONSTRAINT PK_user_password PRIMARY KEY CLUSTERED (user_uid, created_at DESC)
);
