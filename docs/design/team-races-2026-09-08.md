# Team races

The official Stumble Guys [0.80 notes](https://live.web.stumbleguys.com/news/update80) describe points from individual finishes, changing team standings and whole-team qualification. Our implementation uses original courses and an explicit scoring rule: with N starters, places earn N, N−1, …, 1 points. Unfinished couriers earn zero. Teams rank by total points, then their earliest finish, then stable team ID. Scores reset each round. A team with no finish cannot qualify.

All five race courses and Parcel Panic can share a team playlist. Intermediate rounds advance the top half of teams; the final selects one. Every non-forfeited member of a qualifying team advances, including members who did not finish. Team-race falls eliminate the courier for that round. Revival orbs belong only to survival rounds. The round ends when all couriers finish/fall/forfeit, the timer expires, or the qualifying teams cannot be caught even if opposing active couriers take all the next available points.

Physical finish order and team-qualified runner flags have separate meanings. Existing snapshots carry both; late clients derive round points from the same order. Protocol version 5 prevents older clients, which reject team race allocations, from joining. Party editing preserves supported routes and skips the shrinking survival arena, whose team revival behavior has not been authored.

This extends team gameplay; public team matchmaking and other sports/objective team modes remain separate unfinished requirements.
