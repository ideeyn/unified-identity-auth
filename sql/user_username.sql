CREATE TABLE dbo.user_username (
    user_uid   VARCHAR(37)  NOT NULL,
    created_at DATETIME2(3) NOT NULL CONSTRAINT DF_user_username_created_at DEFAULT (SYSUTCDATETIME()),
    username   VARCHAR(50)  NOT NULL,
    deleted_at DATETIME2(3) NULL,
    -- other audit data: deleted_by

    CONSTRAINT PK_user_username PRIMARY KEY CLUSTERED (user_uid, created_at DESC)
);

CREATE UNIQUE NONCLUSTERED INDEX UNCI_user_username_active
    ON dbo.user_username (username)
    WHERE deleted_at IS NULL;
