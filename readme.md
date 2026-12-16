# Unified Identity & Multi-Session Auth Architecture (.NET 10 + Legacy old SQL Server)

So, a `live 25k-user app` needs an upgrade. It previously has a fragile `phone-number-based` *single-session* login (which breaks everytime user change their phone numbers), and separate role login for lightweight side roles (So user with duplicate or multi roles have to do logout-login all the time). 

It's previously subscription based, means you should have `subscription id` first before able to do sign-in. It's also living in different server and different-stack DB that about to sunset. Now I'm asked to allow non-subscribers to have session, to potentially do transactions while still unsubscribed (see my another repo about `segmented marketplace`). So I proposed then implemented *multi-session* with `unified login for all role` (full table redesign and migration) -- **without breaking daily LIVE traffic**.

> This is just an architecture reference snapshot (not a runnable or maintained template). I will just focus on design decisions and flow patterns. I stripped all identifiers on purpose.

---

## Context & Constraints

- **Live traffic**: `~25,000 active users` across *iOS and Android* (Flutter) + web admin (Laravel), sharing a very old SQL-Server database with a desktop ERP.
- **What broke before**:
  - **`phone number` IS the `primary identity`**: Whenever any user changed phone numbers/SIMs, account recovery is not doable without a CS help. and even with CS help, the history are simply lost and desynced (fatal). This is true for the most used role, while the rest of roles are dependent on custom usernames (but still tied to the same phone numbers, like for forgot password).
  - **phone number is not in international format**: So all the time when `people from different country` join the app, it is always a mess in our CS team and we IT should help the process.
  - **Separate login foreach role**: A single phone number can have multiple role, and so far, users just do logout and login all the time. And they are pretty much disintegrated. Which, comes our next problem:
  - **Paid OTP burn**: Password resets and recovery flows depended on paid WhatsApp OTP every single time. On one month, it reached ~40% of our base users, and increased the bill up to 400% of the normal month and becomes a topic in the finance team. the normal month I said, it is ~10% of our base users, which is also arguably too big but the company just used to it.
  - **Different Database and Server**: The ERP system (where each role data is living) is in an old SQL-Server inside a server, while the `user table` and it's `orbital tables` is in young Postgres in another separate server. Latency is real, data drift is also real since they won't ever share a single TRAN / ACID-impossible, and maintenance cost or issue tracking is just hard to do because the `generation-gap` makes them can't do any communication normally. All you can do to trace something is, create a script to do a query in one side, then do the query in the other side (and if it's multiple row, means you do a loop of query), which is a complete recipe for a disaster (and was happening).
- **Team Constraints**: the people assigned to this app are 3 (from the whole department). `one leader` mainly to give direction (not necessarily do the code), `one FE person` that do the Flutter and Laravel side, and `me` that cover both BE and FE (I won't talk about my FE contributions here, focus more on the BE architectural decisions). ~75% of my entire-department know about SQL-server and C# (mainly VB), less of them that know API like dotnet, and no one used to JS. The app was created by a `third-party` vendor team using express as API and Postgres as separate DB, across separate Linux servers that few of us were familiar with.
- **Time Constraints**: We were actively doing another migration for the marketplace, from an add-on feature that only able to do single product checkout to a core feature that do multiple checkout with standard marketplace capabilities (another redesign, story is on another repo). With that on schedule, and many other minor projects, we had this `unified auth` targeted a 45-days deadline before re-launch.
- **Another Constraints**: due to some daily OTP rate-limits, I need to roll this update gradually in several days. So I need to make sure the app is working fine for both side (migrated vs not) at once. Also due to AppStore / PlayStore review delays (which can be a disaster once you need a hotfix on a live app), I need to make things more `server-driven` based, so any changes in future could deliver to users instantly without too much physical app updates. Addition, teams also hate extra tables except really needed, so the amount of tables I can create for this new auth flow is quite limited.
- **So my goal is**: Unify all roles under one immutable `user_uid` with a single login, decouple identity from mutable credentials (so each user can change username, email through OTP or Oauth, phone through OTP. Architecture supports this, but we could add limitations or rules if needed afterward), and cut over that *~25k live users* with **zero downtime**. Due to team constraints, I need to bring-home the tables from Postgres to SQL-Server and migrate the Express to .NET10 API. I also need to make sure the Business logic to live in SQL-Server Stored Procedures instead of API, so more of our team can reach and maintain them (with tradeoffs).

---

## Architecture & Flow
Overall, thw flow looks like this:

### User Flow -- Old Flow, Scattered Logins
This is the mess user see in the old vendor app:

```mermaid
flowchart LR
    GUEST["Guest"] --> REG["Register / Claim Trial"] --> ACC_M["Member / Trial Account"]
    MEM["Member"] --> LOGIN_M["Phone + Password
    (paid OTP on forgets)"]
    TRIAL_APP["App Trial"] --> LOGIN_M --> ACC_M

    TRIAL_DESK["Desktop Trial"] --> NO_APP_1["No Mobile Account
    (manual transaction 
    through CS helpdesk)"]

    ROLE_A["Staff Role A"] --> LOGIN_A["Phone + Password
    (paid OTP on forgets)"] --> ACC_A["Separate Role A Account"]
    ROLE_B["Staff Role B"] --> LOGIN_B["Phone + Password
    (paid OTP on forgets)"] --> ACC_B["Separate Role B Account"]

    ROLE_C["Staff Role C"] --> OTHER_APP["Separate Internal App"]
    ROLE_D["Staff Role D"] --> NO_APP_2["No Mobile Account"]
```
^^ note: `no mobile account` for the `Desktop Trial` means the transaction are done manually through CS helpdesk, everyday. because the old architecture has so many difficulties and non-unified way to handle that --scattered workarounds, which will cost the maintenance and potential data drift if we force it.

why this is a mess? when someone has more than one staff account (yes, it's allowed in our company) or just also has a membership... well, you do logout and login all the time then. good luck remembering all your credentials. Not to mention, everytime you got logged out and `forgot your password`, the only way to reset is through your phone number which is done by `paid WhatsApp OTP`. which means, the `finance team` will be "happy" to see huge numbers of bill.

### User Flow -- My New Flow, Unified Identity
This is what user see in the integrated flow I just proposed then made:

```mermaid
flowchart LR
    GUEST["Guest"] --> LOGIN
    TRIAL_DESK["Desktop Trial"] --> LOGIN
    TRIAL_APP["App Trial"] --> LOGIN
    MEM["Member"] --> LOGIN
    ROLE_A["Staff Role A"] --> LOGIN
    ROLE_B["Staff Role B"] --> LOGIN
    ROLE_C["Staff Role C"] --> LOGIN
    ROLE_D["Staff Role D"] --> LOGIN

    LOGIN["Single Unified Login

    with
    Username + Password

    or 
    Email + Password

    or 
    OAuth Sign-In

    (SMTP email on forgets)
    "] --> ACCOUNT

    subgraph ACCOUNT["Unified Main Account (user_uid)"]
        direction LR
        MKT["Marketplace 
        (No Phone Needed)"]
        OTP["Verify Phone Once 
        (paid whatsapp OTP)"]

        MKT ~~~ CLAIM
        OTP --> CLAIM["Claim Free Trial (if fresh phone)"]
        OTP --> PG_TRIAL["Trial Page (Desktop & App)"]
        OTP --> PG_MEM["Member Page"]
        OTP --> PG_A["Staff Role A Page"]
        OTP --> PG_B["Staff Role B Page"]
        PG_B ~~~ PG_B
        OTP --> PG_OTHER["Other Staff Roles (Extensible)"]
    end
```
everything are unified in one single login. And low cost. because this relies on email, where `Google Workspace SMTP Relay` has up to `10k daily free limit` to send emails.

a --let's say-- 9k hits of `forgot password` in a *single day* could be **FREE** through `G-Workspace SMTP Relay`, while it is a massive bill if done by `paid Whatsapp OTP`. Normally (with VAT or BSP additions) it costs `USD ~$1` for every 37 hits at the time. 9k hits of `forgot password` will cost `USD ~$245`, which is about ~`1.3`x country's `monthly minimum wage` average just in a *single day* --and now you could see why this is a really big deal.

### Program Flow
this is the pov of what you will see as a programmer

```mermaid
flowchart LR
    M["Flutter & Laravel App"] --> AUTH["auth.controller (OAuth / SignIn / Password)"]
    M --> MIG["migrate.controller (Legacy Cutover)"]
    M --> EP["otp.controller (Email & Phone)"]

    AUTH --> G["Google OAuth Verify"]

    subgraph API[".NET 10 Thin API"]
        AUTH --> Q["Shared Query Layer"]
        MIG --> Q
        EP --> Q
    end

    subgraph DB["Old SQL Server (Business Logic)"]
        Q --> U["users (unified user_uid)"]
        U --> MBR["member"]
        U --> STF["staff"]
        U --> TRN["other roles"]
        Q --> CRED["Append-Only Credentials"]
        CRED --> CE["oauth / email"]
        CRED --> CP["phone"]
        CRED --> CU["username - password"]
        Q --> SESS["user_session"]
        SESS --> SM["Multi device session"]
        SESS --> SR["Specific session revocation"]
        Q --> DRIFT["old table drift detection"]
    end

    EP --> SMTP["Google SMTP Email OTP"]
    EP --> WA["Meta Whatsapp OTP via Verihubs"]
```

Ofcourse, this flow comes with some tradeoffs that I will talk about later at the last section. For now, Let me explain how I handle the live flow using this concept

---

## Key Patterns

### 1. Immutable Surrogate Key as Anchor, and Append-Only Credential History

So here what it looks like, the core idea of the user orbiting tables --*(other add-on tables like setting, referral, are hidden from the ER diagram for brevity)*:

```mermaid
erDiagram
    users ||--o{ user_email : has_history
    users ||--o{ user_phone_international : has_history
    users ||--o{ user_oauth : linked_to
    users ||--o{ user_username : has_history
    users ||--o{ user_password : has_history
    users ||--o{ user_session : active_on
    users ||--o{ user_otp_email : requests
    users ||--o{ user_otp_phone : requests

    users {
        varchar user_uid PK
        datetime2 deleted_at
        other others "other profile fields"
    }

    user_email {
        varchar user_uid PK
        datetime2 created_at PK
        varchar email "UNCI where active"
        datetime2 verified_at "verify once in lifetime"
        datetime2 deleted_at
    }

    user_phone_international {
        varchar user_uid PK
        datetime2 created_at PK
        varchar phone_international "UNCI where active"
        datetime2 verified_at "verify once in lifetime"
        datetime2 deleted_at
    }

    user_oauth {
        varchar user_uid PK
        datetime2 created_at PK
        varchar provider_name
        varchar provider_userid "UNCI where active + provider"
        datetime2 deleted_at
    }

    user_username {
        varchar user_uid PK
        datetime2 created_at PK
        varchar username "UNCI where active"
        datetime2 deleted_at
    }

    user_password {
        varchar user_uid PK
        datetime2 created_at PK
        varchar password_hash
        datetime2 deleted_at
    }

    user_session {
        varchar session_key PK
        varchar user_uid FK
        varchar device_platform "and other device data, to trace OS related bugs if occur"
        varchar firebase_token
        datetime2 revoked_at "NULL while active"
    }

    user_otp_email {
        varchar email PK
        datetime2 created_at PK
        varchar user_uid FK
        varchar otp_token UK
        varchar otp_hash "BIN2"
        int try_count
        datetime2 expired_at
        datetime2 validated_at
    }

    user_otp_phone {
        varchar phone_international PK
        datetime2 created_at PK
        varchar user_uid FK
        varchar otp_token UK
        varchar otp_hash "BIN2"
        int try_count
        datetime2 expired_at
        datetime2 validated_at
    }
```

almost all of these tables are append only. the only edit allowed is the user session, where you might fill the device and firebase token column post the session creation. the rest are only create and soft-delete, so history is completely preserved without any extra log table at all. ofcourse it has some tradeoffs, will talk about that in last section. but quick disclaimer, I compensate the query speed by adding some `UNIQUE NONCLUSTERED INDEX`es.

### 2. Verify Phone OTP Once, and Reliance to Google SMTP Email for Unusual Actions

Phone is just something mounted on top of an account. so you only need to verify it once in your account lifetime, until you need to change to the new phone number. Whatsapp/Meta OTP cost drop is guaranteed, from 10% base user per month (with potential spike to 40%) to almost just new users

As for unusual action, such as registration and forgot password / reset, I relied on SMTP which has daily free limit. Except it's exceeded, this is basically free all the time for the company. I also embrace to use the alltime-free Oauth instead, which eliminates the forgot-password problem and has better UX overall, while also has bonus on security side.

### 3. Multi-OTP Support

to boost UX, the resend cooldown need to sit in 30s - 5min interval as far as I know. while the OTP could be valid for 5-15 minutes. when an user asked OTP more than once, failing non-last OTP could cause UX drop and more resend action, which will cost more Whatsapp/Meta bill for the company, which is happening in the old architecture since the OTP just declared in one row with the user_uid (one of the reason of monthly 10% base user OTP hit).

With this table one-to-many relation, it's now supporting the multi-OTP capability. so first OTP stays valid no matter how much resend you triggered as long it doesn't exceed the expiration time.

### 4. Country-Agnostic Phone Number, Hashed Credentials

This is easy and already an industrial standard from the long time ago. But just to mention, old app just failed to implement this in the both DB and API side, which does piling up the IT support ticket whenever new foreign customer need to use the app. I also enforce hashed credentials at the database layer (algorithm details omitted) as an upgrade to meet industrial standard. Ok, next:

### 5. Multi FCM, Multi-Session, and Specific Session Revocation 

Older app placed everything in one row in a table, including firebase FCM token, with no session key. You will never be able to trace how many sessions are made and good luck to guess the FCM token was tied to which session. This also grow FCM failure rate, because it might tied to a terminated session (and no log also).

growing FCM failure rate means you potentially lose app traffic and retention, which translates indirectly into company's income.

With my new `one-to-many` architecture, you can even tell the users how many session they have, on which platform, and give option to terminate them remotely --session specific revocation. Just like Google, Whatsapp, Telegram, and big apps did. FCM is also not an issue anymore, it is eaxctly tied to each separate sessions. you have two logins, means two FCM recorded, means any notification will reach both of your device (which is impossible in the past architecture).

### 6. Security Implementation based on Historical Record

I can now force things, like, reset password should not use last 3 passwords. Or I can also detect suspicious phone number swap, like, `someone` desynced his primary phone number to secondary phone number, then `his friend` try to connect with that primary phone number to get access with that `someone`'s help. I can check the last session activity and compare to the moment of shifting, and, there is no way a number recycled that fast (yes, in our base country, dead phone numbers are recycled by the providers after one-two years, allowed by the government). The same with email either using OTP or Oauth.

### 7. Zero-Downtime Legacy Migration

I added a splash check in FE (yes, most of FE critical parts and integrations -such as FCM, time tamper, caching, so on- are done by me. I handover the UI, FE-test, deployment, and documentation/policies to the FE person then.) that branch the old UI and new UI.

When migration switch is `ON`, any old UI user that open the app will get the migration form, where you only need to verify your email through SMTP OTP or by Oauth. Then optional fields like claiming username, and some minor metadata. Then you are in the new UI.

When migration switch is `OFF`, any old UI users just stay in the old UI like nothing happened. While users with new UI `session-key` will just stay in the new UI. This was done to handle the SMTP daily-limit on purpose, to press down the cost and avoid sudden migration backlash if something goes not as planned, giving us time to release hotfixes from the BE side when needed.

To handle the data, then now I should support both session from the old UI and the new UI. due to our team `DB-centric` rule, it was easy because almost every endpoint are just connected to `self-sufficent` independent `Stored Procedure`. So all I need is just branch the check inside each stored procedure. if no record found in the new table, means user is not migrated yet. if no record found in the old table also, means user is not registered at all, then welcome new user. session collision between the old and the new is just impossible due to different hashing type being used (different length), so it is completely safe.

---

## Verification

All business rules are living in SQL-Server `stored procedure`s. So I'm able to create 2 separate automated test flows. One by pure procedures, and other by pure API calls. Did that in dev environment, which I set it as exact mirror as the production structures.

Here all what my test covered:

- for non migrated users: able to open the app as usual like nothing happened at all when the migration switch (API) is `OFF`, able to get the migration form when the migration switch is `ON` and go to the migrated UI pages
- for migrated users: able to open the migrated UI pages, no matter if the migration switch is `ON` or `OFF` as long as session active.
- new installs will just follow the migration switch, so the OTP daily rate never overcharge by accident. Overcharge is under our control, we can allow or disallow it using the migration switch.
- both migrated and non-migrated UI have the same access to major features that are not subject to auth-migration.
- migration form can be done by both Oauth and email-OTP
- registration form can be done by both Oauth and email-OTP
- login can be done by Oauth, email-password, or username-password
- forgot password does send the reset button to email, on-press will open specific `reset-page` in the app using deeplink service. 
- once a phone linked to an account, no need to do Whatsapp OTP anymore except when SIM/Phone really changes. all unusual actions are done with email OTP instead or Oauth.
- roles that are walled by phone number, are now `all auto-appearing` when the user OTP-verified using the matching phone number, in the same login session (no need multiple logout-login to access separate roles). when they need to change the new phone number, features stays as before, except for phone-walled roles, all they need is just report to the CS and once approved CS can update the phone number from the `Laravel web-admin` side --and the feature will become visible again in user UI.
- app kicks user out if session is revoked.
- app shows minimal tabs when user is not having any session, instead of just plain auth page. so new installs can tweak the app, looking around limited features, before finally decide to register an account (higher conversion rate)

edge cases:
- escaping app during filling the migration or registration form is covered by backend. splash screen in the frontend will check what is still missing in backend, and show back the rest of the form when needed.
- email OTP is stack-able, you can hit multiple OTP resend if allowed by bussiness-logic, and the oldest OTP is still accepted as long as not expired yet. any policy change is possible from stored-procedure if needed later or company changes direction. the same with phone-OTP.
- old usernames can be re-used when some users changed their username, and can also be prohibited. All I need is a change in stored procedure by management's request. I can also play with cooldown before next username change.
- referral codes cannot be reused on change. so old transactions that already used the older referral still able to trace back to the actual referral owner, preserving the full historical story of the referral circulation.

---

## Tradeoffs & Known Limits
- **Stateful DB session check per request**: In past, old app just trust the `user_uid` from the JWT and do direct query to the destination table. This, is very fast with potential security disaster. While in the new architecture, all the time you need to pass the `session-key`, which you need to join to the `users` table to get the actual `user_uid` all the time. Compensation is done by adding appropriate indexes, so speed is less the concern now. This, also allow each changes to be traced down on who actually did the changes, from what device, what session. So the tradeoff is worth the achievements.
- **More joins**: Splitting legacy 1 wide `users` table into several normalized tables requires more joins. I compensated the `query speed` by introducing several `indexes` with filter on activation status. I also create some table view or function for common used joins, which I make sure they have index supports, so they stay light and fast. This worth since the `one-to-many` unlock many capabilities that previously impossible in the old architecture, maintentance and troubleshoot also now is an easy job compared the old jungle no-log that sometimes are just impossible to trace.
- **Transactional table act as log at once**: Due to `team-constraint` where more table is a red flag, I just make each table log-contained instead. this means as the table grows, we will have some dead weight from the history. To overcome this issue, I added several indexes that exclude dead rows, so live performances won't get affected. To clean the tables from very old dead weights, `on-demand` cherry-pick deletion is also possible considering the soft-deletion / revocation of the row compared to current `getdate()` when needed (team documentation).
- **Gradual migration**: Running legacy and normalized tables in parallel during migration adds temporary operational overhead. To compensate this, I added several temporary procedures and function supports.

---

## Repository Layout

- [sql/](sql/) -- Minimum demo of the table mocks (not run-able), matching the ER diagram.
- [net/](net/) -- Representative 5-file `auth` slice (`controller` -> `input` -> `query` -> `model` -> `DTO`), plus `user_migrate` controller.
