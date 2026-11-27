# Module 3: Cloud Database To-Do

Firebase Authentication + Firestore, called over REST with `UnityWebRequest` (the Firebase Unity SDK does not support WebGL). No server.

## Requirements
- Cloud database with at least one table.
- Insert, modify, delete and query: cloud blueprints.
- Additional requirement: user authentication.
- README from the Cloud Databases template and a 4-5 minute demo video.

## Login
- Player name + password (at least 6 characters). Behind the scenes: `name@players.example.com`.
- Names use letters and numbers only and are unique. No password reset.
- "Play as guest": local blueprints, no score submission.

## Data
| Collection | Fields | Read | Create | Update / delete |
|---|---|---|---|---|
| `blueprints` | userId, name, design, savedAt | Owner | Owner | Owner |
| `players` | name, bestAltitude | Owner | Owner | Owner, no delete |
| `scores` | userId, name, altitude, seed, design, date | Anyone | Owner | Owner can only raise it, no delete |

## Saved game
- One document per player in `players`, named with the userId. Names are already unique: Firebase rejects a taken one (ignoring capitals).
- Only the best altitude is saved. Everything else comes from it:
  - Unlocked parts: those whose unlock altitude is reached.
  - Credits: 350 + 6 x best altitude - value of the rocket on the pad (selling refunds the full price).
- Overwritten when a flight beats it.
- New Game sets it back to 0. The leaderboard score stays.
- At login the cloud save wins over the browser's. A new account starts at 0.
- If another player used this browser, empty the pad first.
- Guests keep saving in the browser only.

## Leaderboard
- One score per player (the record's ID is the userId). A better flight replaces it.
- Save only if it beats the player's own score and makes the top 50. Otherwise discard it.
- Records pushed below 50th stay in the database (players cannot delete each other's) but are not listed.
- Show the top 10, plus the player's own row and position if it is 11-50. Below that, show "50+"; with no record, "Not ranked".
- Show a congratulations message when a flight puts the player into the top 10.

## Anti-cheat
- Re-simulate the build with its seed. Accept if the altitude is within 15%.
- Check that the parts exist and respect the part limits.
- Check before saving and when loading (hide records that fail).
- If part stats or physics change, move to a new collection (`scores_v2`).

## Firebase setup
- [ ] Create the project and the Firestore database (production mode)
- [ ] Authentication > Sign-in method > enable Email/Password
- [ ] Copy the Project ID and Web API Key (never commit a service account file)

## Commits
- [x] 1. Add Firebase sign up and login (and token renewal)
- [x] 2. Add login to main menu (create account, log in, guest)
- [x] 3. Add Firestore client and rules (`firestore.rules`, paste into the console)
- [ ] 4. Load blueprints from cloud (new `CloudBlueprintStorage`)
- [ ] 5. Save, overwrite and delete cloud blueprints
- [ ] 6. Save best altitude to the cloud (after a record, New Game resets it)
- [ ] 7. Load saved game at login (best altitude, credits, empty pad)
- [ ] 8. Save wind seed, share flight end rule (watch, skip and check score the same)
- [ ] 9. Add flight validator (build flight parts from a saved design, ±15%)
- [ ] 10. Submit best scores (one per player, top 50)
- [ ] 11. Add leaderboard window (top 10, own position, congratulations message)
- [ ] 12. Fill in module README

All module requirements are met after commit 5 (plus the README and video).

## Limitations / future work
- The base size (best tier bought) is not saved, and rounding can shift credits by a few.
- The saved game is not checked for cheating: a player can edit their own.
- The score check cannot prove the player owned the parts.
- Password reset.
