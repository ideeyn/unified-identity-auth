CREATE TABLE dbo.user_otp_email (
    email        VARCHAR(254) NOT NULL,
    created_at   DATETIME2(3) NOT NULL CONSTRAINT DF_user_otp_email_created_at DEFAULT (SYSUTCDATETIME()),
    user_uid     VARCHAR(37)  NOT NULL,
    otp_token    VARCHAR(40)  NOT NULL
        CONSTRAINT DF_user_otp_email_token DEFAULT ('email-' + LOWER(REPLACE(NEWID(), '-', ''))),
    otp_hash     VARCHAR(255) COLLATE Latin1_General_BIN2 NOT NULL,
    try_count    INT          NOT NULL CONSTRAINT DF_user_otp_email_try_count DEFAULT 0,
    expired_at   DATETIME2(3) NOT NULL,
    validated_at DATETIME2(3) NULL,
    -- other otp data: otp_channel ('EMAIL'), otp_note

    -- Composite natural PK supports multi-OTP (resending doesn't invalidate prior unexpired codes)
    CONSTRAINT PK_user_otp_email PRIMARY KEY CLUSTERED (email ASC, created_at DESC),
    CONSTRAINT CK_user_otp_email_expired   CHECK (expired_at > created_at),
    CONSTRAINT CK_user_otp_email_try_count CHECK (try_count >= 0),
    CONSTRAINT CK_user_otp_email_validated CHECK (
        validated_at IS NULL OR (validated_at >= created_at AND validated_at <= DATEADD(second, 60, expired_at))
    )
);

CREATE UNIQUE NONCLUSTERED INDEX UNCI_user_otp_email_token
    ON dbo.user_otp_email (otp_token);

CREATE NONCLUSTERED INDEX NCI_user_otp_email_user
    ON dbo.user_otp_email (user_uid);
