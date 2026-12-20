# Day 61: authentication (JWT)

Notes from Day 61. Day 62 added roles, a policy and ownership checks on top of this.

- `POST /api/v1/auth/register | login | refresh | logout`. Access token: JWT, 15 minutes (sub, jti, name, role). Refresh token: opaque random string, 14 days, stored with expiry, revocation and ReplacedBy, rotated on every use; presenting a revoked one revokes the whole chain.
- All four token validations are on, ClockSkew 30 seconds. Order endpoints require a token (401 documented).
- **The signing key in appsettings.json is temporary until Day 63.**
- Dev seed logins, password `Passw0rd!`: 0911000001 and 0911000002 (customers), 0911100001 (restaurant 1, verified), 0911100003 (restaurant 3, not verified), 0911200001 (courier).
- Not done yet: revoking all refresh tokens on password change (there is no change-password endpoint).
