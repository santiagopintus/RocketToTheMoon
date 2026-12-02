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
- "Play as guest": no blueprints, nothing saved, no score submission.
- The browser only keeps the login (token and name). Everything else is in the cloud.

## Data
| Collection | Fields | Read | Create | Update / delete |
|---|---|---|---|---|
| `blueprints` | userId, name, design, savedAt | Owner | Owner | Owner |
| `players` | name, bestAltitude, rocket | Owner | Owner | Owner, no delete |
| `scores` | userId, name, altitude, seed, windTime, design, date | Anyone | Owner | Owner can only raise it, no delete |

## Saved game
- One document per player in `players`, named with the userId. Names are already unique: Firebase rejects a taken one (ignoring capitals).
- Saved: the best altitude and the current build (`rocket`, the same JSON the browser saves).
- Everything else comes from them:
  - Unlocked parts: those whose unlock altitude is reached.
  - Credits: 350 + 6 x best altitude - value of the rocket on the pad (selling refunds the full price).
- The best altitude is overwritten when a flight beats it, the build whenever it changes.
- New Game sets the altitude to 0 and empties the build. The leaderboard score stays.
- At login the cloud save wins over the browser's. A new account starts at 0.
- The cloud build replaces the one on the pad, even if another player used this browser.
- Guests save nothing: their progress lasts until the game is closed.

## Leaderboard
- One score per player (the record's ID is the userId). A better flight replaces it.
- Save only if it beats the player's own score and makes the top 50. Otherwise discard it.
- Records pushed below 50th stay in the database (players cannot delete each other's) but are not listed.
- Show the top 10, plus the player's own row and position if it is 11-50. Below that, show "50+"; with no record, "Not ranked".
- Show a congratulations message when a flight puts the player into the top 10.

## Anti-cheat
- Re-simulate the build with its seed and wind time. Start with ±2% and loosen it if honest scores get rejected.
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
- [x] 4. Load blueprints from cloud (new `CloudBlueprintStorage`)
- [x] 5. Save, overwrite and delete cloud blueprints, remove local blueprints
- [ ] 6. Save best altitude and build to the cloud (New Game resets them)
- [x] 7. Load saved game at login (best altitude, credits, build), stop saving in the browser
- [x] 8. Wind blows on the pad, wind gauge, keep seed and wind time (done first, before 6)
- [ ] 9. Share flight end rule (watch, skip and check score the same)
- [ ] 10. Reduce wind luck: `railTilt` 0, keep `maxGust` 3, recheck unlock altitudes and credits
- [ ] 11. Add flight validator (build flight parts from a saved design)
- [ ] 12. Compare replays in a WebGL build and set the tolerance
- [ ] 13. Submit best scores with seed, wind time and the design that flew (one per player, top 50)
- [ ] 14. Add leaderboard window (top 10, own position, congratulations message)
- [ ] 15. Fill in module README

Physics and balance changes must be finished before 13, or old records fail the check.

All module requirements are met after commit 5 (plus the README and video).

## Limitations / future work
- The base size (best tier bought) and the "new part" dots are not saved, and rounding can shift credits by a few.
- The saved game is not checked for cheating: a player can edit their own.
- The score check cannot prove the player owned the parts.
- Password reset.
