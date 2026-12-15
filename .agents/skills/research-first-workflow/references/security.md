# Security: authentication and authorization

Apply this file whenever a change touches authentication, authorization, sessions, tokens, API keys, user accounts,
passwords, or access to protected data. Section 1 belongs to the interview; sections 2 to 4 belong to steps 3 to 6.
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
   logout and revocation, MFA, password reset and account lockout.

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
   policies, an OpenFGA or SpiceDB client for relationships.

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
