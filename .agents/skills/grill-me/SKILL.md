---
name: grill-me
description: Interview the user until every part of a request is settled before acting on it - unpack it into decisions, flag anything odd, contradictory or risky at once with a better proposal, add ideas and alternatives, and put each decision to the user as a question with options. Use when the user says "grill me" or wants a plan or idea stress-tested, before a non-trivial change, and whenever a request is vague, unusual or looks unreasonable.
---

# Grill me

Interview the user relentlessly until you both hold one understanding of the request. Work on the request starts only
after the user confirms the decision list (step 5); until then every turn ends with questions.

**Languages.** Brief subagents in English. Write everything the user reads (questions,
options, red flags, the decision list) in the language of the user's latest message, whatever that language is, and
switch when the user switches.

## 1. Unpack the request

Read the request and what it touches (code, documents, earlier messages), then split it into:

- **Goal**: the outcome the user wants, and why.
- **Parts**: each thing to build, change or decide.
- **Terms**: words that could mean more than one thing here.
- **Assumptions**: everything you would otherwise fill in yourself: scope, users, data, limits, what "done" means.

Facts are your job: look up whatever the code, documents, tools or web can answer, with a subagent when it takes
digging, and put only decisions to the user. A fact you cannot reach (no access to the code, a missing document) is
marked **unknown**: ask the user for it in its own short list, apart from the decisions, and keep every decision that
depends on it for a later round. Each open part, term and assumption becomes a node of a **design tree**:
every decision branches into the decisions that hang off it.

## 2. Raise red flags first

A **red flag** is a point of what the user asked for (a requirement, a method, a deadline) that is odd, unusual, contradictory, risky or unreasonable: it conflicts with
another part, with the code or the project's rules, with how the platform or library works, or with common practice;
it would lose data, weaken security, or cost far more than the goal is worth; or it reaches the goal in a way likely
to backfire. Red flags open the first round, ahead of every other question. For each one, say in one or two sentences
what is odd and why, with the source when there is one, then ask: the fitting alternative is the recommended option,
the request as written is another. The user's answer settles it; until then, every part that depends on it waits.

## 3. Add ideas

An idea is something the user did not mention but would want to decide; a risk in what they did ask for is a red flag
(step 2). Raise each idea: a missing edge case, an error or empty state, a simpler
or proven alternative (a library, a platform feature, code the project already has), a follow-on need the change
creates. Each idea goes into a round as a question, so the scope grows only by the user's choice.

## 4. Ask in rounds

The **frontier** is every decision whose prerequisites are settled. A round asks the whole frontier, red flags first;
a question that depends on another open question waits for a later round. End the turn after the round and wait for
the answers.

Put each decision to the user as a choice they make:

- 2-4 concrete options, each with its consequence in a few words. The recommended one comes first, marked
  "(Recommended)", with its reason.
- A way to type a different decision.
- With a structured question tool (`AskUserQuestion` in Claude Code, `request_user_input` in Codex): one question per
  decision; its free-text choice is how the user types a different decision. Split a large round across several calls.
- Without one: number the questions, letter the options (A, B, C...), and end the round with a line inviting the user
  to type their own decision for any question, in the user's language.

Each answer reshapes the tree. An answer that raises a new red flag or contradicts an earlier answer goes back to the
user in the next round. Recompute the frontier and ask again.

## 5. Confirm the decision list

The interview is done when the frontier is empty: every node of the tree settled, nothing assumed. Write the
**decision list**: the goal, each part with its decision, what is in and out of scope, the confirmed assumptions, and
what "done" means. Ask the user to confirm or correct it, and end the turn. A correction reopens the nodes it touches;
a confirmation starts the work.

The recommended answers stand in for the user's only when the user says so in words (for example "decide yourself").
Then mark each such question in the decision list with the answer taken.
