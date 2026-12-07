CREATE TABLE dbo.user_email (
    user_uid    VARCHAR(37)  NOT NULL,
    created_at  DATETIME2(3) NOT NULL CONSTRAINT DF_user_email_created_at DEFAULT (SYSUTCDATETIME()),
    email       VARCHAR(254) NOT NULL,
    verified_at DATETIME2(3) NULL,
    deleted_at  DATETIME2(3) NULL,
    -- other audit data: deleted_by

    CONSTRAINT PK_user_email PRIMARY KEY CLUSTERED (user_uid, created_at DESC),
    CONSTRAINT CK_user_email_format CHECK (
        email LIKE '%_@__%.__%' AND email NOT LIKE '%@%@%' AND email NOT LIKE '%..%' AND email NOT LIKE '% %'
    ),
    CONSTRAINT CK_user_email_verified CHECK (
        verified_at IS NULL OR (verified_at >= created_at AND (deleted_at IS NULL OR verified_at <= deleted_at))
    )
);

CREATE UNIQUE NONCLUSTERED INDEX UNCI_user_email_active
    ON dbo.user_email (email)
    WHERE deleted_at IS NULL;
