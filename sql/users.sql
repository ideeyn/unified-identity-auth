CREATE TABLE dbo.users (
    user_uid   VARCHAR(37)  NOT NULL
        CONSTRAINT DF_users_user_uid DEFAULT ('user-' + LOWER(REPLACE(NEWID(), '-', ''))),
    deleted_at DATETIME2(3) NULL,
    -- other profile & audit fields: full_name, photo, is_male, birthdate, created_at, updated_at, updated_by, deleted_reason

    CONSTRAINT PK_users PRIMARY KEY CLUSTERED (user_uid)
);
