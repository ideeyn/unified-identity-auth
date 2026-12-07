CREATE TABLE dbo.user_phone_international (
    user_uid            VARCHAR(37)  NOT NULL,
    created_at          DATETIME2(3) NOT NULL CONSTRAINT DF_user_phone_created_at DEFAULT (SYSUTCDATETIME()),
    phone_international VARCHAR(18)  NOT NULL,
    verified_at         DATETIME2(3) NULL,
    deleted_at          DATETIME2(3) NULL,
    -- other audit data: deleted_by

    CONSTRAINT PK_user_phone_international PRIMARY KEY CLUSTERED (user_uid, created_at DESC),
    CONSTRAINT CK_user_phone_e164 CHECK (
        phone_international LIKE '+[1-9]%'
        AND phone_international NOT LIKE '+%[^0-9]%'
        AND LEN(phone_international) BETWEEN 9 AND 16
    ),
    CONSTRAINT CK_user_phone_verified CHECK (
        verified_at IS NULL OR (verified_at >= created_at AND (deleted_at IS NULL OR verified_at <= deleted_at))
    )
);

CREATE UNIQUE NONCLUSTERED INDEX UNCI_user_phone_active
    ON dbo.user_phone_international (phone_international)
    WHERE deleted_at IS NULL;
