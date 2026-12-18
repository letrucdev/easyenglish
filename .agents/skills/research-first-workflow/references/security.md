# Security: authentication and authorization

Apply this file whenever a change touches authentication, authorization, sessions, tokens, API keys, user accounts,
passwords, or access to protected data. Section 1 belongs to the interview; sections 2 to 4 belong to steps 3 to 6;
section 5 lists the standards to cite in all of them.
The depth of security (OWASP risks, threat models, a framework's security internals) still comes from the agent skills
looked up in [library-first.md](library-first.md) section 3, for example `npx skills find owasp`,
`npx skills find spring-security` or `npx skills find auth0`.

## 1. Ask the user how to authenticate and authorize

First look up what the project already uses: installed auth libraries, their config, the decision log. An existing
choice is the default; changing it is the user's decision.

Then ask the user, in the interview, every question below that the project's documents and decision log do not
already answer. Give a recommended answer for each, based on the stack in use, with its source URL. A library or
provider whose vendor publishes an agent skill (section 3) counts in its favour; say so in the recommendation.

1. **Authentication method** (one or more):
   - server-side session with a cookie;
   - self-issued JWT bearer tokens (access and refresh);
   - OAuth 2.0 / OpenID Connect login with an external provider (Google, GitHub, Microsoft, ...);
   - a hosted identity provider (Auth0, Okta, Keycloak, Amazon Cognito, Firebase Auth, Clerk, Supabase Auth, ...);
   - SAML 2.0 single sign-on with an enterprise identity provider, or LDAP / Kerberos against Active Directory;
   - API keys or client credentials for machine-to-machine calls;
   - passkeys / WebAuthn, magic links, mTLS.
2. **The app's role in OAuth 2.0**, when OAuth is chosen: client (signs users in), resource server (validates access
   tokens), or authorization server (issues tokens). Recommend a provider or an existing server (Keycloak, Spring
   Authorization Server, ...) over building an authorization server.
3. **Authorization model**:
   - role-based (RBAC): users get roles, code checks roles;
   - permission-based: code checks permissions or scopes, roles only group permissions;
   - attribute- or policy-based (ABAC): rules over user, resource and context;
   - ownership or relationship-based (ReBAC): for example only the owner or a team member may edit;
   - tenant isolation in a multi-tenant app.
   Also ask where the roles and permissions come from (the database, the identity provider's token claims, config)
   and who manages them.
4. **Session and token details**, where they apply: where the client stores tokens, lifetimes, refresh and rotation,
   logout and revocation, MFA (TOTP authenticator codes, passkeys), password reset and account lockout.
5. **Compliance**: whether the system must meet a standard from section 5, such as PCI DSS for payment card data,
   ISO/IEC 27001, or an OWASP ASVS level a customer requires. Its requirements bind the answers above.

When no one can answer, take the recommended answers. Record every question, answer and source in the decision log.

## 2. A library implements the chosen method and model

Every piece of the chosen method and model comes from a library that supports exactly that method and that model.
Never hand-write:

- password hashing and comparison;
- token creation, signing and verification (signature, `exp`, `iss`, `aud`, allowed algorithms);
- OAuth 2.0 / OIDC flows: redirects, `state`, PKCE, code exchange, JWKS fetching and key rotation;
- session handling, cookie flags and CSRF protection;
- the role, permission or policy check itself;
- MFA codes, WebAuthn ceremonies, and random tokens for resets or API keys.

Take the first of these that supports the chosen method and model, checked against its documentation at the version
in use:

1. The framework's own security module, for example Spring Security (with its OAuth2 client and resource server),
   ASP.NET Core Authentication and Authorization, Laravel Sanctum, Passport or Fortify with Gates and Policies, Django's
   auth and permissions or Django REST framework permissions, NestJS with Passport and guards, Devise with Pundit or
   CanCanCan in Rails.
2. The identity provider's official SDK, for example the Auth0, Okta or Firebase Admin SDKs, or Keycloak's adapters.
3. A maintained library for that method or model, for example `jose` or `openid-client` for tokens and OIDC,
   Auth.js or Better Auth, a Passport strategy, Argon2 or bcrypt for passwords, CASL or Casbin for permissions and
   policies, Open Policy Agent for policies kept outside the code, an OpenFGA or SpiceDB client for relationships.

Ask before adding a library that is not installed. If the installed library does not support the chosen method or
model, say so and propose one that does, instead of filling the gap by hand. Write only the glue its documentation
shows: configuration, mapping claims to roles or permissions, policy definitions.

## 3. Agent skills for the chosen auth libraries

Once the method, model and libraries are chosen, look up an agent skill for each of them, following the steps of
[library-first.md](library-first.md) section 3: every authentication library, identity provider SDK and
authorization or policy library the change uses, installed or newly chosen.

- Search by the library and by the library with the framework, for example `npx skills find auth0` and
  `npx skills find auth0 express`, `npx skills find better-auth`, `npx skills find clerk`,
  `npx skills find spring-security`, `npx skills find keycloak`, `npx skills find casl`.
- Prefer the skill the library's own vendor publishes, for example `auth0/agent-skills` for Auth0,
  `better-auth/skills` for Better Auth and `clerk/skills` for Clerk; take the one for the framework in use (such as
  `auth0-express` or `clerk-nextjs-patterns`) together with the general one.
- A community skill (not from the vendor) gets a closer look before you propose it: its source repository, install
  count, how recently it changed, and whether it matches the library version in use. No skill, vendor or community,
  overrides the library's official documentation (the workflow's step 2).
- Show the user each candidate (name, source, installs, what it covers) and ask before installing it. Once approved,
  load it before designing the auth code and follow it within the project's rules and this file.
- When no skill is found, or the user cannot be asked, follow [library-first.md](library-first.md) section 3:
  ask the user what to do, or go on with the official documentation and record the open question.

### Signs of hand-written auth

Replace each of these with the library:

- a JWT split and base64-decoded to read claims without verifying it;
- secrets or tokens compared with `==` instead of a constant-time comparison;
- MD5, SHA-1 or a plain SHA-256 used to hash passwords;
- tokens made with a non-cryptographic random generator (`Math.random`, `rand()`);
- role or permission checks written inline in controllers (`if (user.role === "admin")`) instead of the library's
  guard, policy, middleware or annotation;
- hand-built OAuth redirects and callbacks, hand-set cookie flags.

## 4. Rules the code keeps

- Deny by default: every protected route, handler and data query goes through the library's check, on the server,
  for the specific resource (ownership, tenant), not only in the UI.
- Roles, permissions and scopes are enums or constants in one place ([clean-code.md](clean-code.md)).
- Secrets come from configuration or a secret store, never from code, the repository or logs; passwords and tokens are
  never logged.
- Responses follow the library or framework: 401 when unauthenticated, 403 when not allowed, and messages that do not
  reveal whether an account exists.
- Tests cover each boundary of the model: an allowed user, a denied user, an anonymous request, and another user's or
  tenant's resource.

**Record**: the chosen method and model with the user's answers, and for each piece the library, its version and the
documentation URL, the agent skill found for it (or none) and the user's decision, plus any glue written by hand
and why.

## 5. Standards to cite, always at their latest version

Name the standard behind a method, model or rule when you recommend it in section 1, record it, or report a finding
against it. Security standards are revised (RFC 9846 replaced RFC 8446 for TLS 1.3; OWASP ASVS 5.0 replaced 4.0;
PCI DSS v4.0.1 replaced v4.0), so the code and the records always follow the latest published version:

- **Check before every use.** Each time you recommend, apply, record or review against a standard, open its source
  and confirm the version is the latest; the tables below only show where to start. For an RFC, read the
  "Obsoleted by" and "Updated by" lines on `rfc-editor.org/info/rfcNNNN`, and also read the RFCs that update it.
  For W3C, open the `w3.org/TR/<shortname>/` page and take the latest Recommendation. For the others, open the
  publisher's own page (OpenID Foundation, OASIS, FIDO Alliance, NIST CSRC, OWASP, ISO, PCI SSC). A web search
  alone does not confirm a version.
- **Follow the latest published version.** Write the code, the configuration and the records against it. A draft
  (an IETF Internet-Draft, a W3C Working Draft, a NIST public draft) does not replace a published version; name it
  in the record when it would change the answer.
- **Older versions are findings.** When the project, a library or its configuration follows an older version (TLS
  1.2 allowed, an ASVS 4.0 checklist, an obsoleted RFC), report it and propose the upgrade.
- **An older version is accepted only when all of these hold**; otherwise it is a must-fix:
  1. a valid reason requires it: a real constraint such as clients, partners or a provider that cannot use the
     latest version yet, not convenience;
  2. it is not dangerous: its publisher has not deprecated it and it has no known break. For TLS that means TLS
     1.2 configured as BCP 195 says (RFC 9325 and the RFCs that update it), never TLS 1.0 or 1.1 (RFC 8996) or SSL;
  3. it is limited to where the constraint applies, for example a separate listener or endpoint for the legacy
     clients while the rest of the service keeps the latest version;
  4. the user approved it, and the record names who approved it, the reason and when to review it again.
  When the latest version cannot be followed, say so, show the user these four points, and ask.
- **Record** the version and its source URL, with the date you checked it.

The tables were checked on 2026-12-13.

### Authentication

| Standard | Identifier | What it is for |
|---|---|---|
| OpenID Connect (OIDC) | OIDC Core 1.0 incorporating errata set 2 (also ISO/IEC 26131:2024) | Identity layer on OAuth 2.0: an ID token (a JWT) proves who signed in. SSO for web and mobile apps. |
| WebAuthn / FIDO2 | W3C WebAuthn Level 3 (Recommendation, 2026), FIDO CTAP 2.3 | Passwordless sign-in with passkeys, biometrics or security keys (YubiKey), based on public-key cryptography. |
| SAML 2.0 | OASIS SAML V2.0 with Approved Errata 05 | XML assertions exchanged between an identity provider (IdP) and a service provider (SP). Enterprise SSO. |
| TOTP / HOTP | RFC 6238 / RFC 4226 | One-time codes from the time or a counter (authenticator apps), used as a second factor for MFA. |
| LDAP / Kerberos | RFC 4511 / RFC 4120 | Central sign-in on a company network, such as Active Directory. |
| Mutual TLS (mTLS) | RFC 9846 (TLS 1.3); RFC 8705 with OAuth | Both sides prove who they are with X.509 certificates. Service-to-service calls between microservices. |

### Authorization

| Standard or model | Identifier | What it is for |
|---|---|---|
| OAuth 2.0 | RFC 6749; RFC 9700 for its security best practice; OAuth 2.1 is an IETF draft (check its status) | Delegated access: a third-party app acts for the user with an access token and never sees the password. |
| JWT (JSON Web Token) | RFC 7519, signed as JWS (RFC 7515); RFC 8725 for its security best practice | Self-contained token of a header, a payload of claims and a signature, carrying identity and permissions. |
| RBAC | ANSI INCITS 359-2012 (R2022), the NIST RBAC model | Permissions by role (admin, editor, viewer). Simple to start; the number of roles grows as rules get finer. |
| ABAC | NIST SP 800-162 | Rules over attributes of the user, resource, action and environment, for example edit a file only when the user's department owns it and during office hours. |
| ReBAC | Google Zanzibar (USENIX ATC 2019) | Access from a graph of relationships: user A owns folder X, folder X contains file Y, so A may act on Y. |
| Open Policy Agent (OPA) | CNCF graduated project | Policy engine that keeps authorization rules out of the application code, written in the Rego language. |

### Security frameworks and compliance

| Standard | Identifier | What it covers |
|---|---|---|
| TLS 1.3 | RFC 9846 (obsoletes RFC 8446) | Encryption of data in transit; drops the weak algorithms of TLS 1.2 and earlier. |
| OWASP Top 10 / ASVS | OWASP Top 10:2025, OWASP ASVS 5.0.0 | The ten most common web application risks, and the checklist for verifying an application's security. |
| NIST Cybersecurity Framework | NIST CSF 2.0, NIST SP 800-53 Rev. 5 (release 5.2.0) | Risk management framework and catalogue of security controls. |
| ISO/IEC 27001 | ISO/IEC 27001:2022 with Amd 1:2024 | Information security management system (ISMS) for an organization and its processes. |
| PCI DSS | PCI DSS v4.0.1 | Required for any system that stores, processes or transmits payment card data. |
| Zero Trust Architecture | NIST SP 800-207 (SP 1800-35 shows how to build it) | Never trust, always verify, whether a request comes from inside or outside the network. |
