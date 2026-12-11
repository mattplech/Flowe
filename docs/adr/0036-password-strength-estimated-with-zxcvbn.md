# 0036. Password strength estimated with zxcvbn

- **Status:** Accepted (2026-11-24)
- **Date:** 2026-11-24
- **Revised:** 2026-12-11 (the example name is English, "John Smith"; the decision is unchanged)
- **Related:** requirements §6.1, §5.5 · architecture: [Authentication](../architecture.md#13-authentication), [Security](../architecture.md#22-security), [Libraries](../architecture.md#24-libraries), [Configuration](../architecture.md#configuration) · ADR 0012, ADR 0028

## Context

The password policy rejects passwords that are easy to guess, offline (§6.1). ADR 0012 implemented this as an exact-match list: SecLists' one million most common passwords, cut to the 46,296 entries of 12 or more characters. An exact list misses the variants people actually type. `testpassword123` isn't on it, although `password1234` and `weekpassword123` are, and so is every other combination of a common word, a second word and a number or a year. Cutting the list to 12+ characters also drops the short base words that such variants are built from.

The policy has no composition rules (§6.1), so the only defence against a weak 12-character password is recognising it.

## Decision

- **The server estimates how many guesses a password needs, with zxcvbn.** zxcvbn finds the patterns that cracking tools try first: common passwords, dictionary words, names, keyboard runs (`qwertyuiop`), repeats, sequences, dates, years and l33t spellings, alone and combined. It adds up the guesses for the cheapest combination and reports a score from 0 to 4. The .NET port is `zxcvbn-core` (MIT), in Infrastructure behind the Application port `IPasswordStrength`.
- **The setting `FLOWE_PASSWORD_MIN_STRENGTH` sets the score a password needs: 2, 3 or 4, by default 3.** Below it, the password is refused with the field error `too_weak`. Any other value stops the app at startup with an error that names the setting.
  - **3 is the default:** about 10⁸ guesses, zxcvbn's "safely unguessable" level for a slow-hashed password store. It accepts three unrelated words, which the setup page suggests.
  - **4** (about 10¹⁰ guesses) suits installations whose users have password managers.
  - **2** (about 10⁶ guesses) suits installations that value easy passwords over resistance to an offline attack on a leaked database.
  - **0 and 1 aren't allowed:** they accept `password1234`-style passwords, which would make the check almost meaningless.
- **Words tied to the account count against the password:** the username, each word of the display name, and "flowe". They are passed one word at a time, because zxcvbn finds "Smith" in a password but not the phrase "John Smith". The existing rule that a password must not contain the username stays, with its own error.
- **The web app shows the estimate while the password is typed**, with zxcvbn-ts (`@zxcvbn-ts/core` with its common and English dictionaries, MIT): a strength meter under the field, and, while the score is below the threshold, the score needed with zxcvbn's warning and suggestions. It uses the same account words as the server.
- **The web app learns the threshold from the server.** The system status (`GET /api/v1/system/status`), which every page already loads, includes it as `passwordMinStrength`. The web app is built once for every installation, so the value can't be part of the build, and with one source the two sides can't disagree on it.
- **The server has the final word.** The web app doesn't block sending the form: the server reports every invalid field at once (§5.5), including `too_weak`, and the page shows its errors as for any other field.
- **The dictionaries load only when needed.** In the browser they weigh about 850 kB compressed, so they are fetched when a page first asks for an estimate, not with the app.
- **The common-password list is removed**, with its embedded file and notice. zxcvbn's own dictionaries contain the most common passwords.

## Alternatives considered

- **Keeping the list and adding rules for variants** (refusing "password" anywhere, or stripping trailing digits before the lookup). Small, but each rule catches one family of variants, and the list would have to grow back to its short entries for the stripping to find anything.
- **A larger list** (all one million entries, or the Have I Been Pwned corpus offline). Still exact matching, so still blind to new combinations, and tens to hundreds of megabytes in the image.
- **Have I Been Pwned's online range API.** Finds breached passwords well, but sends a hash prefix of every new password to a third party; the policy must work offline (§6.1).
- **A fixed threshold.** Simpler, but installations differ: one whose users all have password managers can demand more than one whose users type their passwords.
- **4 as the default.** Refuses many passwords that would take years to crack against a slow hash, and makes setup frustrating without a password manager.
- **2 as the default.** About 10⁶ guesses: within reach of an offline attack on a leaked database, even with slow hashing.
- **Allowing every score from 0 to 4.** 0 or 1 would turn the policy off in all but name; an installation that wants that is better served by a visible decision to change the code.
- **A threshold in the web app's build, or a setting of its own.** The image ships one build for every installation, and a second setting could disagree with the server's.
- **Blocking the form in the browser.** Gives feedback before sending, but hides the errors of the other fields until the password is fixed, and would refuse a password the server accepts wherever the two ports disagree.
- **One implementation for both sides** (the server running zxcvbn-ts, or the browser asking the server). The server would need a JavaScript runtime; asking the server on every keystroke sends the password over the network before the user has decided to use it.

## Consequences

- Variants of common passwords, and passwords built from the user's own name, are refused, while passphrases of a few unrelated words pass.
- The server and the web app use two ports of zxcvbn. `zxcvbn-core` follows the original zxcvbn and hasn't had a release since 2021; zxcvbn-ts is maintained and has newer dictionaries. Their scores agree on the passwords in the tests, but can differ on others. When they do, the meter may call a password good that the server then refuses, with its usual field error. Replacing `zxcvbn-core` with a maintained port, if one appears, needs no other change.
- The dictionaries are English plus zxcvbn's common lists. Czech words and names are recognised only through the account's own words.
- The setup page downloads about 850 kB more the first time a password is typed. Pages that never estimate a password don't load it.
- Requests that change a password (registration, password change and reset, in later steps) use the same port and threshold.
- Changing the setting affects only new passwords; existing ones stay valid until they are changed.
