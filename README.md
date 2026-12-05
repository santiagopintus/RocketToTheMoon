# Overview

As a software engineer, I wanted to learn how to connect a game to a cloud database: signing players in, saving their progress online and sharing scores, all without running my own server.

Rocket Workshop is a 3D rocket-building game for the browser. You buy parts, assemble a rocket, launch it, and earn credits from the highest altitude it reaches. Players log in with a name and password, and their best altitude, the rocket on the pad and their saved blueprints are stored in Firebase. A leaderboard shows the top 10 flights, and every score is re-flown by `FlightValidator` to check it is real.

How to play:
* Create an account or log in (or play as a guest, which saves nothing).
* Drag parts from the store onto the rocket, then press Launch.
* Save your rocket as a blueprint to load it later from any browser.
* Beat your best altitude to climb the leaderboard.

My purpose was to practice authentication, database design and security rules in a real project.

[Software Demo Video](http://youtube.link.goes.here)

# Cloud Database

The game uses Google Firebase: Firebase Authentication for login and Cloud Firestore as the database. Both are called over REST with `UnityWebRequest`, because the Firebase Unity SDK does not support WebGL. Access is controlled by `firestore.rules`.

Firestore has three collections:
* `blueprints`: saved rocket designs (userId, name, design, savedAt). Only the owner can read, create, update or delete them.
* `players`: one saved game per player (name, bestAltitude, rocket). Credits and unlocked parts are worked out from the best altitude.
* `scores`: one leaderboard score per player (name, altitude, and the flight with its seed, wind time and design). Anyone can read it, and a score can only go up.

# Development Environment

* Unity 6, Blender (3D models), Firebase console, Git and GitHub
* C# (Unity engine, UnityWebRequest, TextMeshPro and Input System packages)

# Useful Websites

* [Enjoy the game online!](https://santiagopintus.github.io/RocketToTheMoon/)
* [Firestore REST API](https://firebase.google.com/docs/firestore/use-rest-api)
* [Firebase Auth REST API](https://firebase.google.com/docs/reference/rest/auth)
* [Firestore Security Rules](https://firebase.google.com/docs/firestore/security/get-started)
* [Unity Documentation](https://docs.unity3d.com/)

# Future Work

* Password reset
* Check saved games for cheating, not only scores
* Music and mobile touch support
