CREATE TABLE dbo.user_otp_phone (
    phone_international VARCHAR(18)  NOT NULL,
    created_at          DATETIME2(3) NOT NULL CONSTRAINT DF_user_otp_phone_created_at DEFAULT (SYSUTCDATETIME()),
    user_uid            VARCHAR(37)  NOT NULL,
    otp_token           VARCHAR(40)  NOT NULL
        CONSTRAINT DF_user_otp_phone_token DEFAULT ('phone-' + LOWER(REPLACE(NEWID(), '-', ''))),
    otp_hash            VARCHAR(255) COLLATE Latin1_General_BIN2 NOT NULL,
    try_count           INT          NOT NULL CONSTRAINT DF_user_otp_phone_try_count DEFAULT 0,
    expired_at          DATETIME2(3) NOT NULL,
    validated_at        DATETIME2(3) NULL,
    -- other otp data: otp_channel ('WHATSAPP'), otp_note

    -- Composite natural PK supports multi-OTP (resending doesn't invalidate prior unexpired codes)
    CONSTRAINT PK_user_otp_phone PRIMARY KEY CLUSTERED (phone_international ASC, created_at DESC),
    CONSTRAINT CK_user_otp_phone_format CHECK (
        phone_international LIKE '+[1-9]%' AND phone_international NOT LIKE '+%[^0-9]%' AND LEN(phone_international) BETWEEN 9 AND 16
    ),
    CONSTRAINT CK_user_otp_phone_expired   CHECK (expired_at > created_at),
    CONSTRAINT CK_user_otp_phone_try_count CHECK (try_count >= 0),
    CONSTRAINT CK_user_otp_phone_validated CHECK (
        validated_at IS NULL OR (validated_at >= created_at AND validated_at <= DATEADD(second, 60, expired_at))
    )
);

CREATE UNIQUE NONCLUSTERED INDEX UNCI_user_otp_phone_token
    ON dbo.user_otp_phone (otp_token);

CREATE NONCLUSTERED INDEX NCI_user_otp_phone_user
    ON dbo.user_otp_phone (user_uid);
