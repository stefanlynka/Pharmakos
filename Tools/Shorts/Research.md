# Short-form vertical video for Hecatomb: research notes (December 2026)

Scope: TikTok, YouTube Shorts and Instagram Reels as a marketing channel for a PC roguelike deckbuilder on Steam (demo live, release about February 2027). This is input for an automated Unity capture -> ffmpeg/Python -> MP4 pipeline.

How to read it: sources follow each group of claims. Platforms publish few organic specs (most numbers come from ad specs or third-party measurements), so where sources disagree I give the range and pick the conservative value. Values marked **(heuristic)** are practitioner convention or my own derivation, not a sourced figure.

---

## 0. What changed recently (2024-2026)

| When | Change | Why it matters here |
|---|---|---|
| Oct 15 2024 | YouTube Shorts can be up to **3 min** (square or vertical). | Longer Shorts are allowed, but see the next row. |
| Oct 2024 on | A Short **over 1 min with any active Content ID claim is blocked worldwide**. Under 1 min, the old rules apply. | Keep Shorts under 60 s unless the audio is 100% yours and not registered with Content ID. |
| Dec 2024 to 2025 | Instagram **Trial Reels**: shown only to non-followers first; good ones can go to followers automatically after 72 h. | A free A/B test of hooks. |
| Jan 2025 | Instagram Reels: up to 3 min are recommended to new audiences. Longer reels (up to 20 min) are **not recommended** to non-followers. | Keep Reels at 3 min or less (in practice far shorter). |
| Mar 31 2025 | A YouTube Shorts "view" now counts **every start or replay**. The old metric is now "engaged views" (Advanced mode). | Judge Shorts by engaged views and "viewed vs swiped away", not raw views. |
| Early 2025 | Industry writers report a sharp drop in TikTok organic reach for strategies that used to work (anecdotal, no hard data). | Don't rely on TikTok alone. Post to all three. |
| Dec 2025 | Instagram caps hashtags at **5** per post or Reel (some reports say comment hashtags count too). | Use 3-5 precise tags. |
| Jan 2026 | TikTok US joint venture closed. The US recommendation model is being **retrained on US-only data**. | Reach patterns may shift. Diversify. |
| Apr 2026 | Instagram's originality rules now apply platform-wide and **account-level**: accounts that mostly repost lose recommendations, and originals replace reposts in recommendations. A watermark doesn't count as "meaningful change". | Upload clean, native masters. Never repost TikTok-watermarked files. |
| Apr 2026 | GameDiscoverCo: short-form video is a key discovery method for **36%** of surveyed Steam fans (ahead of forums at 29% and media sites at 28%). Paid creator network Jestr split: 44M views Instagram, 34M YT Shorts, 32M TikTok (March 2026). | Instagram and Shorts matter as much as TikTok now. |

Sources: [YouTube Help: three-minute Shorts](https://support.google.com/youtube/answer/15424877?hl=en) · [Meta: Trial Reels](https://about.fb.com/news/2024/12/trial-reels-try-content-non-followers-first-see-what-perfo/) · [Instagram creators blog: trial reels](https://creators.instagram.com/blog/instagram-trial-reels) · [Sirency, citing Instagram's Record a reel page and creator FAQ](https://www.sirency.com/blog/instagram-reels-safe-zone) · [TechCrunch: Shorts view counting](https://techcrunch.com/2025/03/26/youtube-is-changing-how-youtube-shorts-views-are-counted) · [Search Engine Journal: engaged views](https://www.searchenginejournal.com/youtube-changes-shorts-view-counts-no-change-to-monetization/543005/) · [Outlook Respawn: indie discovery problem](https://respawn.outlookindia.com/gaming/gaming-originals/the-indie-game-discovery-problem-is-getting-worse) · [Social Media Today: Instagram hashtag limit](https://www.socialmediatoday.com/news/instagram-implements-new-limits-on-hashtag-use/) · [Business Today: 5 hashtags, Dec 19 2025](https://www.businesstoday.in/technology/news/story/no-more-hashtag-stuffing-instagram-limits-hashtag-usage-to-just-5-per-reel-and-post-507444-2025-12-19) · [TechCrunch: US TikTok deal](https://techcrunch.com/2025/12/30/heres-whats-you-should-know-about-the-us-tiktok-deal) · [MacRumors: deal closes Jan 2026](https://www.macrumors.com/2026/01/23/tiktok-avoids-us-ban-deal-officially-closes/) · [PetaPixel: Instagram reposted-content policies (Apr 2026)](https://petapixel.com/2026/04/30/new-instagram-policies-target-reposted-content/) · [GameDiscoverCo: everything about short-form video & games (Apr 17 2026)](https://newsletter.gamediscover.co/p/everything-you-want-to-know-about)

---

## 1. Technical specs

### 1.1 Video and container

| | TikTok | YouTube Shorts | Instagram Reels |
|---|---|---|---|
| Canvas | 1080x1920, 9:16 (ads min 540x960) | 1080x1920, 9:16 (1:1 also counts as a Short; 16:9 never does) | 1080x1920, 9:16 (min 720 wide; soft after recompression) |
| Frame rate | 23-60 fps accepted; 30 or 60 typical | Match source: 24/25/30/48/50/60 | 30 min; 60 if footage supports it |
| Max length | Upload of a finished file reported up to 60 min (in-app recording 10 min); ads up to 10 min | **3 min** (blocked if over 1 min with a Content ID claim) | Upload up to 15-20 min, but **only 3 min or less is recommended to non-followers** |
| Codec | H.264 MP4 (MOV ok) | H.264 High profile, progressive, CABAC, 2 B-frames, VBR, closed GOP = half the frame rate, 4:2:0, BT.709, moov at front | H.264 MP4, AAC 128 kbps or more |
| Bitrate | No official figure (ads: at least 516 kbps); third parties say 6-8 Mbps or more | 1080p SDR: **8 Mbps** at 24-30 fps, **12 Mbps** at 48-60 fps (YouTube's recommended upload settings) | Not published; it recompresses heavily |
| File size | Reported ~72 MB (Android app), ~287 MB (iOS app), 500 MB (web/ads) and up | 256 GB (irrelevant) | 4 GB |
| Audio | AAC | AAC-LC (or Opus), **48 kHz**, stereo 384 kbps recommended | AAC, 128 kbps or more |

Upload from desktop web (TikTok Studio, YouTube Studio, Instagram on desktop or Meta Business Suite) where possible: phone apps re-encode or cap file sizes harder. **(heuristic)**

Sources: [TikTok Ads: video ad specs](https://ads.tiktok.com/help/article/video-ads-specifications?lang=en) · [TikTok TopView specs](https://ads.tiktok.com/help/article/tiktok-reservation-topview?lang=en) · [Metricool: TikTok length limits](https://metricool.com/tiktok-video-length/) · [Descript: TikTok video size](https://descript.com/blog/article/tiktok-video-size) · [YouTube: recommended upload encoding settings](https://support.google.com/youtube/answer/1722171?hl=en) · [YouTube Help: three-minute Shorts](https://support.google.com/youtube/answer/15424877?hl=en) · [Hopper HQ: Instagram Reel size (Sep 2026)](https://www.hopperhq.com/blog/instagram-reel-size/) · [Sirency (Instagram length limits)](https://www.sirency.com/blog/instagram-reels-safe-zone)

### 1.2 Loudness

- **YouTube** normalizes to about **-14 LUFS** integrated and only turns loud uploads down, never quiet ones up. Peak ceiling: -1 dBTP.
- **TikTok and Instagram** publish no target. Most practitioners mix to **-14 LUFS, -1 dBTP**. One outlier claim says -10 to -12; it is unsourced, so ignore it.
- AAC re-encoding by the platforms can add about 0.5-1 dB of inter-sample peaks, so a **-1.5 dBTP** ceiling is safer. **(heuristic)**

Sources: [OpenClip: LUFS targets by platform](https://openclip.app/learn/audio-normalization) · [Fora Soft: LUFS targets per platform 2026](https://www.forasoft.com/learn/audio-for-video/articles-audio/lufs-targets-per-platform-2026) · [dev.to: the -14 LUFS standard for Reels/TikTok/Shorts](https://dev.to/arthurvalle1_a2586dd2b4bc/mastering-for-reels-tiktok-and-youtube-shorts-the-lufs-14-standard-2ck5)

### 1.3 UI safe zones at 1080x1920

None of the three publishes an organic-post safe zone. TikTok ships downloadable ad templates (the zone shrinks with caption length), and Meta gives percentages. The third-party measurements below disagree by a lot: bottom insets range from about 300 to 672 px. The conservative set (Socialync, measured Oct 2026, built from TikTok's official template and Meta's percentages) is the one to design to.

| Platform | Top | Bottom | Left | Right | Notes |
|---|---|---|---|---|---|
| TikTok | 240 | 660 | 120 | 120 | Action column about 180 px wide on the right, from about y=840 down. Lighter estimates: top 108, bottom 270-320, right 100-120 |
| Instagram Reels | 269 (14%) | 672 (35%) | 65 (6%) | 65 (6%) | Buttons cover the **rightmost ~21% (≈230 px) of the bottom 40%** (y > ~1150). Profile grid crops the cover to 3:4 (1080x1440): 240 px off top and bottom |
| YouTube Shorts | 288 | 672 | 48 | 192 | Expanded description can push the bottom higher. Lighter estimate: top 120, bottom 300, right 96 |

**Combined conservative safe area (largest inset per side):**
- Left 120, right 192, top 288, bottom 672, which gives **x 120-888, y 288-1248 (768 x 960 px)**.
- Also keep text out of **x > 850 when y > 1150** (Instagram's button column).
- That is the "never covered" zone for hook text, captions, the logo and the CTA.
- The gameplay itself can and should fill the whole frame. Keep the **focal action** (the card being played, the number popping, the hit) inside roughly **x 60-960, y 160-1600** (the lighter estimates), ideally centred around y ≈ 800-900.

Sources: [Socialync safe zones (measured Oct 11 2026)](https://www.socialync.io/tools/safe-zones) · [Hopper HQ: Meta percentages](https://www.hopperhq.com/blog/instagram-reel-size/) · [Sirency: Meta safe-zone percentages and sources](https://www.sirency.com/blog/instagram-reels-safe-zone) · [Adaptly: safe zones guide](https://adaptlypost.com/blog/social-media-safe-zones-2027-complete-guide) · [Revid: YouTube Shorts safe zone](https://www.revid.ai/youtube-shorts-safe-zone) · [Quso: TikTok dimensions (Jun 2026)](https://quso.ai/blog/tiktok-dimensions) · [TikTok Ads: safe zone files](https://ads.tiktok.com/help/article/video-ads-specifications?lang=en) · [Remotion social safe-zone overlays (PNG overlays for checking)](https://www.remotion.dev/elements/overlays/social-safe-zones/)

Pipeline tip: render a debug pass with each platform's UI overlay PNG (Remotion and Socialync provide them) composited on top, and eyeball it before publishing.

---

## 2. What works for indie game short-form marketing

### 2.1 The realistic picture first

- **Conversion is low and very uneven.** Reported view-to-wishlist rates:

  | Case | Views | Wishlists | Rate |
  |---|---|---|---|
  | Mortal Rite (TikTok, 2022) | 126M total | ≈62k | ≈0.05% (1 in 2,000+) |
  | Howtomarketagame TikTok case | 571k | 2,900 | ≈0.5% |
  | The Matriarch | 715k | 13,000 | ≈1.8% |
  | The Matriarch | 4.5M | ≈10,000 | ≈0.2% |
  | How Many Dudes (two YouTube Shorts) | not given | 769 | n/a |

  Plan on **0.1-0.5%**.
- **It's a "sugar high".** In August 2026 Chris Zukowski (howtomarketagame) called short video "currently the most potent form of social media", but short-lived. In the How Many Dudes case the Shorts didn't wake Steam's algorithm. The demo, Next Fest and launch did. Use shorts as **kindling around big beats** (demo updates, festival, release date announcement, launch week), not as a standalone strategy.
- **Most videos flop.** Most get under 1,000 views, and one hit a month counts as a win (presskit.gg, Feb 2026). Each video is a lottery ticket, so volume and consistency matter.
- **Genre warning.** Roguelike deckbuilders show genre fatigue: GameDiscoverCo's Bramble Royale analysis (Apr 2025) found a polished game that "lacked a marketable hook" and didn't look easy to learn at a glance. Jestr says showcase content works less well for strategy games and for games that aren't visually striking.
  - **Implication:** lead with what is *not* generic. That means the dark Greek-myth setting, sacrifice and offerings (blood, bone), the gods' rituals and the River Styx tribute. Make every clip readable in about 5 s without knowing the rules.
- **Where the audiences are.**
  - **YouTube Shorts** overlaps with Reddit users, so "more hardcore/niche games have a chance to pop here". Commenters are more knowledgeable and critical.
  - **Instagram** is "a very visual app", skews slightly older, and optimizes for shares.
  - **TikTok** is the youngest and most mainstream; co-op "friendslop" dominates.
  - For a dark, niche deckbuilder: **Shorts and Instagram are at least as important as TikTok**.
  - **Shorts are also searchable for months.** TikTok and Reels have short shelf lives.

Sources: [Game Developer / GameDiscoverCo: Mortal Rite 120M views, 60k wishlists (Aug 2022)](https://www.gamedeveloper.com/game-platforms/this-game-used-tiktok-to-get-120m-views-60k-steam-wishlists-) · [howtomarketagame: seven tips for TikTok](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/) · [Game Developer: The Matriarch, 400 to 20,000 wishlists (Apr 2022)](https://www.gamedeveloper.com/game-platforms/from-400-to-20-000-wishlists-with-1-video-how-tiktok-can-make-your-game-go-viral) · [howtomarketagame: How Many Dudes part 3 (Aug 21 2026)](https://howtomarketagame.com/2026/08/21/part-3-the-week-of-the-golden-age-how-many-dudes/) · [presskit.gg: TikTok indie game marketing (Feb 2026)](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [GameDiscoverCo: why did this excellent roguelike deckbuilder fail to scale? (Apr 2025)](https://newsletter.gamediscover.co/p/why-did-this-excellent-roguelike) · [GameDiscoverCo: short-form video & games (Apr 2026)](https://newsletter.gamediscover.co/p/everything-you-want-to-know-about)

### 2.2 Hook (first 0.5-2 s)

- Viewers decide in about **1 s** (Zukowski), **1.5 s** (Indie Game Joe, Aug 2026) or **half a second** for the visual (presskit). The game should be understandable in about 5 s.
- **Show the most interesting moment first.** Devs bury it because it feels like a spoiler. No logos, no intros, no slow pans over empty scenes.
- **State the topic in on-screen text in the first 1-2 s** (Derek Lieu via GameDiscoverCo): "a title card that says something about your game, then show the thing."
- Hook types reported to work:
  - a challenge or question ("Can you beat this?")
  - a joke with a punchline
  - a striking look
  - a specific, niche statement of what is unique
  - references the audience already knows (The Matriarch's anime and Roblox references drove about 20% of its comments)
  - a reply to a viewer's comment (Shroom and Gloom, a roguelike deckbuilder, got more than 1M Instagram views in a few days from "a simple reply to a community question")
- The first frame matters: no fade-in from black. Frame 0 should already be the hook image. **(heuristic, consistent with all the above)**

Sources: [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/) · [80.lv: Indie Game Joe (Aug 18 2026)](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe) · [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [GameDiscoverCo: TikTok practical advice (Derek Lieu)](https://newsletter.gamediscover.co/p/tiktok-practical-advice-for-big-discovery) · [PC Gamer: the art of making effective game trailers](https://www.pcgamer.com/the-art-of-making-effective-game-trailers) · [Shroom and Gloom devlog (Apr 2025)](https://teamlazerbeam.itch.io/shroom-and-gloom/devlog/935572/our-games-going-viral-shroom-and-gloom-dev-log-apr-2025)

### 2.3 Formats that perform for indie games

| Format | Evidence | Hecatomb take |
|---|---|---|
| **Satisfying gameplay loop or combo payoff** | Loops count as extra views; best for "juicy" games (presskit, Zukowski, Bugnet) | A chain of follower deaths feeding a ritual, a board wipe, a huge damage number. End on the frame that matches the start so it loops |
| **"This card/ritual is broken"** / big payoff | Common genre format; payoff first, then "how" | Text: "This ritual to Hades is too strong", then show it, then ask "Nerf it?" |
| **Devlog moment ("I'm making a game where...")** | 15-30 s devlog clips; a specific, surprising opening line beats "welcome back"; dev to camera gets the highest engagement (presskit); face plus subtitles performed best for Mortal Rite | "I made a deckbuilder where you pay for cards in blood and bone" |
| **Before/after polish** | Hard cut, not a fade; lead with the most dramatic change; skip it if the change is small (presskit) | Old menu vs temple flight; old card vs painted card |
| **Process or progression** | Mortal Rite's "great wall" progression got 8.5M views | Sculpt to in-game altar; concept to card |
| **Questions and polls to drive comments** | Matriarch: asking for ideas brought hundreds of comments; Joe ends every post with "Would you play this?" | "Which god would you sacrifice to?" "Would you take Charon's deal?" "Rate this card 1-10" |
| **Reply-to-comment videos** | Pinned replies boost both videos (Zukowski case); Shroom and Gloom's viral reel was a reply | Answer "how does X work?" with a clip |
| **Myth explainer ("In myth... so in my game...")** | Jestr: storytelling / "learned something" content; Mortal Rite: simplified explainers do well | "Charon wanted a coin for the crossing. In Hecatomb you pay him in rituals." |
| **POV** | Common TikTok framing; no hard data | "POV: you just angered Hera" |
| **Bugs and funny moments** | Shareable and humanizing (presskit, Derek Lieu) | Use sparingly; they clash with the "dark and grand" tone |
| **Serialized "Day X"** | Needs 2+ posts a week | Countdown to the February 2027 launch |

Low production values often *outperformed* polished trailers on TikTok (Zukowski 2022, Derek Lieu). Real gameplay beats cinematics (Joe 2026). For Hecatomb: a polished in-engine look is fine, but it has to feel like *gameplay you could play*, not an ad.

Sources: [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [Bugnet: YouTube Shorts for indie marketing (Jun 2026)](https://bugnet.io/blog/youtube-shorts-for-indie-game-marketing) · [Mortal Rite case](https://www.gamedeveloper.com/game-platforms/this-game-used-tiktok-to-get-120m-views-60k-steam-wishlists-) · [The Matriarch case](https://www.gamedeveloper.com/game-platforms/from-400-to-20-000-wishlists-with-1-video-how-tiktok-can-make-your-game-go-viral) · [80.lv: Indie Game Joe](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe) · [ziva.sh: what to post as a game developer](https://ziva.sh/blogs/tiktok-youtube-shorts-for-game-developers) · [GameDiscoverCo: TikTok practical advice](https://newsletter.gamediscover.co/p/tiktok-practical-advice-for-big-discovery) · [GameDiscoverCo (Apr 2026)](https://newsletter.gamediscover.co/p/everything-you-want-to-know-about)

### 2.4 Length

- **Gameplay clips:** about 10-15 s. **Devlog clips:** 15-30 s (presskit). Joe: "about one minute works well."
- TikTok data (Fanpage Karma, 32k videos): **0-10 s gets the highest completion**; **30-90 s gets about 2x the interactions**; no universal optimum.
- Shorts (Opus): 21-34 s for completion; 31-60 s for total watch time.
- **Hard constraints:** Shorts over 60 s with any Content ID claim are blocked; Reels over 3 min aren't recommended.
- **Recommendation:** make most videos **12-30 s**, payoff clips 8-15 s, never over 59 s.

Sources: [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [Fanpage Karma: TikTok video length](https://www.fanpagekarma.com/insights/optimal-tiktok-video-length/) · [Opus: ideal Shorts length](https://www.opus.pro/blog/ideal-youtube-shorts-length-format-retention) · [Shortimize: length sweet spots](https://www.shortimize.com/blog/video-length-sweet-spots-tiktok-reels-shorts) · [80.lv: Indie Game Joe](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe)

### 2.5 Pacing and cut cadence

- No platform data supports a fixed "cut every N seconds". Practitioners describe **1-3 s between "beats"** (a cut, zoom, text change or VFX hit) for TikTok-style content and 2-4 s for MrBeast-style content. The first retention dip is around **5-7 s**, so put a second hook or reset there.
- "Retention editing is not the same as cutting fast": every cut must earn the next moment. Joe: match the pace to the game's mood (fast cuts can undercut a slow, grand mood).
- The Matriarch's later videos were "sped up and more dynamic". A deckbuilder's real-time pace is slow, so speed up animations between key beats (1.25-2x) and play the payoff at 1x. **(heuristic)**

Sources: [CapCut: pattern interrupts](https://www.capcut.com/create/pattern-interrupt-technique-short-form-video) · [Cursa: pacing and retention timing](https://cursa.app/en/page/pacing-pattern-interrupts-and-retention-timing-guides) · [Livecounts: MrBeast pattern interrupts](https://livecounts.io/blog/youtube/how-mrbeast-uses-pattern-interrupts-every-4-seconds) · [Opus: 13.5M-clip editing tips (Jun 2026)](https://www.opus.pro/blog/video-editing-tips) · [80.lv: Indie Game Joe](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe) · [The Matriarch case](https://www.gamedeveloper.com/game-platforms/from-400-to-20-000-wishlists-with-1-video-how-tiktok-can-make-your-game-go-viral)

### 2.6 On-screen text, captions and sound-off

- Assume sound is off (Joe). Captions are expected; videos without them are "highly frowned upon", and text is absorbed faster than speech (Derek Lieu).
- About 80% of clips in OpusClip's 13.5M-clip dataset carry captions, most of them animated.

Sources: [GameDiscoverCo: TikTok practical advice](https://newsletter.gamediscover.co/p/tiktok-practical-advice-for-big-discovery) · [Opus: 13.5M clips](https://www.opus.pro/blog/video-editing-tips) · [80.lv: Indie Game Joe](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe)

### 2.7 Looping endings and the CTA

- **Loops:** a seamless loop makes replays count as views. On Shorts, every replay now counts as a view, so loops matter there too. Match the last frame to the first (same camera, same board state, or a cut on the same motion).
- **CTA (Zukowski):** "always include a CTA. Make it big and clear, and keep it on screen for 3 seconds." Use "link in bio" to drive traffic. Plain "follow and wishlist" reminders on their own performed *worse* in his case.
- **CTA (Mortal Rite):** an end animation *showing someone wishlisting* the game, plus framing the wishlist as "free support for a small team", improved conversion.
- **CTA (Joe):** end with the game's name and a question.
- **CTA (Bugnet):** end every Short by naming the game aloud and on screen.
- **Platform-specific CTA wording:**
  - Steam search traffic often comes from people who saw the video on a phone and searched later on PC (Zukowski). So "Search HECATOMB on Steam" is as useful as a link.
  - On Shorts, links in descriptions and comments are **not clickable** (since Aug 2023). Use the channel link, or the Short's **Related video** link pointing to a long-form trailer.
- **Loop vs end card is a trade-off.** A static end card breaks the loop. Overlay the CTA on the *last 3 s of live gameplay* rather than cutting to a still card, then loop. A/B test this against a 2 s end card. **(heuristic)**

Sources: [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/) · [Mortal Rite case](https://www.gamedeveloper.com/game-platforms/this-game-used-tiktok-to-get-120m-views-60k-steam-wishlists-) · [80.lv: Indie Game Joe](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe) · [Bugnet](https://bugnet.io/blog/youtube-shorts-for-indie-game-marketing) · [YouTube Help: sharing links](https://support.google.com/youtube/answer/13748639?hl=en) · [TechCrunch: links disabled on Shorts (Aug 2023)](https://techcrunch.com/2023/08/10/youtube-is-disabling-links-on-shorts-to-cut-down-on-spam) · [vidIQ: related links](https://vidiq.com/blog/post/youtube-related-links-connect-shorts-long-videos)

---

## 3. Audio

### 3.1 Trending sounds vs original audio

- **TikTok:**
  - **Business accounts** only get the **Commercial Music Library** (600k-1M tracks); trending hits are not cleared for them.
  - **Personal accounts** see the full library, but the music licence still doesn't cover content that *promotes a product*. So a game promo set to a chart song is legally grey even on a personal account.
  - Zukowski's 2022 tip ("use a trending song, even muted, for an algorithm boost") predates the business-account limits and carries that licensing risk.
- **Instagram:** the licensed library is for "personal, non-commercial use". Some business accounts and post types lose access, and the fallback is Meta's **Sound Collection** (royalty-free).
- **YouTube Shorts:**
  - Shorts Audio Library songs can be used for up to 90 s (some 60 or 30 s) and create an undisputable special claim.
  - **A claimed Short over 1 min is blocked worldwide.**
  - YouTube Audio Library (royalty-free) tracks don't get Content ID claims.
- **Best default: original audio, meaning the game's own music and SFX.** It is fully licensed, carries the game's identity, and works on all three platforms and on business accounts. On TikTok it also becomes an "original sound" others can reuse.
- **Watch for Content ID on your own soundtrack.** If the soundtrack is ever distributed through a service that registers it with Content ID, your own Shorts get claimed, and over 60 s they get blocked. Don't register it, or whitelist the channel. **(standard practice)**

Sources: [Soundstripe: TikTok music licensing rules](https://www.soundstripe.com/blogs/tiktok-music-licensing-rules) · [Soundstripe: why only commercial sounds](https://www.soundstripe.com/blogs/why-can-i-only-use-commercial-sounds-on-tiktok) · [TikTok Business: Commercial Music Library](https://ads.tiktok.com/business/en-US/blog/audio-library-royalty-free-music) · [Neal Schaffer: TikTok business account](https://nealschaffer.com/tiktok-business-account/) · [Instagram Help: music for business accounts](https://help.instagram.com/ipad-app/402084904469945) · [YouTube Help: Music eligibility for Shorts](https://support.google.com/youtube/answer/13486873?hl=en) · [YouTube Help: three-minute Shorts](https://support.google.com/youtube/answer/15424877?hl=en) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)

### 3.2 Voiceover vs text-only

- **Face and voice:** developers talking to camera get the highest engagement; screen-recording-only content "still works but averages lower" (presskit). Mortal Rite's best videos had the dev's face *and* subtitles.
- **Voiceover over B-roll** is the standard "showcase creator" format (Jestr).
- **Text-to-speech** worked in 2022's "homemade" TikTok style (Zukowski). It would clash with a dark, grand tone.
- **For an automated pipeline:** default to **text-only with game audio** (sound-off safe). Test a **dev-voice VO** variant for devlog-type clips. If you use VO, caption it word for word.

Sources: [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [Mortal Rite case](https://www.gamedeveloper.com/game-platforms/this-game-used-tiktok-to-get-120m-views-60k-steam-wishlists-) · [GameDiscoverCo (Apr 2026)](https://newsletter.gamediscover.co/p/everything-you-want-to-know-about) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)

### 3.3 Mix levels **(heuristic; no platform publishes these)**

- Final master: **-14 LUFS integrated, -1.5 dBTP, LRA ≤ 11**.
- Game-audio-only clips: music bed about **8-10 dB below** the SFX hits (card slam, death, ritual fire), so impacts read on phone speakers.
- With VO: voice sits at about -14 LUFS short-term; duck the music to **12-15 dB below the voice** (sidechain, 50-100 ms attack, 300-500 ms release).
- Phone speakers lose everything below about 200 Hz: keep a mid-range layer on low "dread" sounds (brass, choir) so they don't vanish.
- Start audio at full level on frame 0 (no fade-in): the first sound confirms the hook.

---

## 4. Posting practice

### 4.1 Cadence and judging

- **Cadence:**
  - presskit: **2-3 posts a week**; batch-edit once a week (10-15 min an edit); cross-post the next day.
  - Joe: 1 clip a week, about 30 min of work.
  - Mortal Rite posted every ~2 days (253 videos).
  - Bugnet: pick a rhythm you can keep "in your worst week" and hold it for months.
- **Judge by retention, not views:**
  - average watch time and full-watch percentage (Mortal Rite's best predictors)
  - YouTube's "viewed vs swiped away": about 70-79% is typical and **80% or more is strong** (third-party, unofficial)
  - Shorts engaged views (not raw views since March 2025)
- **How many before judging:** sources only say most videos get under 1,000 views and one hit a month is good. A reasonable rule: give a *format* **8-10 posts over about 4-6 weeks** before dropping it. **(heuristic)**
- **Iterate on flops:** repost underperformers with a new hook (The Matriarch: nearly the same content went from 10k to 7M views). Make more of whatever hits.

Sources: [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [80.lv: Indie Game Joe](https://80.lv/articles/the-secrets-to-viral-success-in-game-marketing-according-to-indie-game-joe) · [Bugnet](https://bugnet.io/blog/youtube-shorts-for-indie-game-marketing) · [Mortal Rite case](https://www.gamedeveloper.com/game-platforms/this-game-used-tiktok-to-get-120m-views-60k-steam-wishlists-) · [1of10: Shorts analytics](https://1of10.com/blog/youtube-shorts-analytics/) · [Subscribr: Shorts metrics](https://subscribr.ai/p/youtube-shorts-analytics-metrics-viral) · [The Matriarch case](https://www.gamedeveloper.com/game-platforms/from-400-to-20-000-wishlists-with-1-video-how-tiktok-can-make-your-game-go-viral)

### 4.2 Cross-posting and watermarks

- Post **the same clean master** natively to all three; never download a TikTok and re-upload it.
  - Instagram has said since 2021 that it makes reposts carrying TikTok watermarks less discoverable.
  - Its 2026 originality rules treat a watermark as not a meaningful change, and judge originality at **account level**.
- Stagger uploads by a day or two to see which platform responds (presskit).
- A clip that flops on one platform can hit on another. Shroom and Gloom: 200k on TikTok, then more than 1M on Instagram.

Sources: [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [Fast Company: Instagram & TikTok watermarks](https://www.fastcompany.com/90744109/instagram-tiktok-algorithm-adam-mosseri) · [PetaPixel (Apr 2026)](https://petapixel.com/2026/04/30/new-instagram-policies-target-reposted-content/) · [Shroom and Gloom devlog](https://teamlazerbeam.itch.io/shroom-and-gloom/devlog/935572/our-games-going-viral-shroom-and-gloom-dev-log-apr-2025)

### 4.3 Hashtags, titles and descriptions

- **TikTok:**
  - About **3-5** niche tags (#indiegame #gamedev #roguelike #deckbuilder #greekmythology). Hashtags help classify the audience but don't add views by themselves (Zukowski).
  - Captions are searchable: put keywords in the caption text.
- **Instagram:** **5 hashtags max** (Dec 2025); a mix of broad and niche.
- **YouTube Shorts:**
  - Write titles for **search**, e.g. "Roguelike deckbuilder where you sacrifice to Greek gods" rather than "check this out".
  - YouTube shows up to 3 hashtags by the title; #shorts isn't required.
  - Prefer evergreen framing (explain a mechanic) over dated updates, since Shorts are found through search for months.
  - Set the Short's **Related video** to a long-form trailer or "What is Hecatomb" video; long-form converts wishlists better (Bugnet).
- **Descriptions:** game name, one line of hook, "Free demo / Wishlist on Steam" plus the URL (clickable on TikTok and Instagram bios only; plain text elsewhere).

Sources: [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/) · [Social Media Today: Instagram 5 hashtags](https://www.socialmediatoday.com/news/instagram-implements-new-limits-on-hashtag-use/) · [YouTube Help: hashtags](https://support.google.com/youtube/answer/6390658?hl=en) · [Bugnet](https://bugnet.io/blog/youtube-shorts-for-indie-game-marketing)

### 4.4 Best times

- Buffer (millions of posts):
  - TikTok: **6-11 pm daily**, plus weekend mornings
  - YouTube Shorts: **4-7 pm Fri-Sat** (best: Fri 4 pm)
- Sprout (2026): Instagram **Tue 1-7 pm, Wed 12-9 pm** in the audience's local time.
- Zukowski (2022): 8 am and 2 pm PST for TikTok.
- All sources agree audience time zone and consistency matter more than the exact slot. Steam's core audience is US and Europe, so **US evening (≈ 6-9 pm ET, which is midnight-3 am CET)** or **US afternoon / EU evening (≈ 12-3 pm ET)** are the two candidates to test. **(heuristic)**

Sources: [Buffer: best time to post (2026)](https://buffer.com/resources/best-time-to-post-social-media/) · [Shopify: best times (Sprout data)](https://www.shopify.com/blog/best-times-post-social-media) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)

### 4.5 Account setup

- **TikTok:**
  - **Business account:** link in bio without a 1,000-follower minimum (some sources dispute this), analytics and ads, but only the Commercial Music Library.
  - **Personal account:** needs 1,000+ followers for a bio link; full music library (licence caveat above).
  - If you use original audio anyway, **business is the better fit**.
  - Account type is not a ranking signal per TikTok's published signals.
  - Put a Steam link with UTM in the bio. Zukowski's case tracked only about 10% of traffic through UTMs; the rest arrives as Steam search.
- **Instagram:** a Creator or Business account gives insights and Trial Reels (one 2026 guide says 200+ followers for these account types).
- **YouTube:** add channel links (Steam, Discord) near the Subscribe button, and pin a long-form "What is Hecatomb" video.
- Use the same handle everywhere (e.g. the game name), and the same avatar (the logo or a strong card icon). **(heuristic)**
- **Paid:** TikTok ads rarely pay off for indies. Small Spark Ads boosts ($50-100) on a post already doing well organically (around 50k views) can be worth it (presskit).

Sources: [Streamlabs: TikTok link in bio](https://streamlabs.com/content-hub/post/how-to-add-link-in-bio-to-tiktok) · [Shopify: TikTok bio link](https://www.shopify.com/blog/how-to-add-link-to-tiktok-bio) · [Buffer: TikTok bio link caveats](https://buffer.com/resources/how-to-put-a-link-in-tiktok-bio) · [Neal Schaffer: business account](https://nealschaffer.com/tiktok-business-account/) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/) · [Buffer: Instagram Trial Reels](https://buffer.com/resources/instagram-trial-reels/) · [Bugnet](https://bugnet.io/blog/youtube-shorts-for-indie-game-marketing) · [presskit.gg](https://presskit.gg/field-guides/tiktok-indie-game-marketing)

---

## 5. Typography and on-screen text

Most sources here are caption-tool vendors, so treat the numbers as starting points.

- **Font size at 1080x1920:**
  - Floor **48 px**; captions commonly **55-80 px**; or 7-10% of frame height for prominent text.
  - Contrast matters more than size.
- **Weight and stroke:** bold (700+). Every source agrees on a dark outline: about **3-4 px at small sizes**, plus an optional soft shadow. Scale the stroke with the font: about 8% of font size. **(heuristic)**
- **Words per screen:**
  - **1-3 words** at a time for punchy, word-by-word "karaoke" captions (highlight the current word)
  - **3-5 words** for explanatory phrases
  - Opus: 1-2 words per beat
- **Position:** centre or upper-middle beats the bottom third (it collides with the platform UI). Stay clear of the right-side buttons.
- **CTA:** big, 3 s on screen.
- **Reading time (heuristic):** hold any text block at least **1.0 s**. Budget about **0.3 s per word + 0.5 s** (a 6-word hook needs about 2.3 s). Never change text faster than 250 ms a word.
- **Brand fit for Hecatomb** (Docs/StyleGuide.md allows two typefaces):
  - Use **Cinzel Bold** for the hook headline and the game name.
  - Use **Alegreya Sans Black/ExtraBold** for running captions, since Cinzel's small caps are harder to read word by word.
  - Colours: Bone `#E8DCC2` text with a Kiln Black `#141110` stroke. Highlight the active word or key term in Terracotta `#D9733F` (or Votive Gold `#D9B45A` for numbers and costs, sparingly).
  - Offering words can take their offering colour (Blood `#9E1B22` needs a light stroke to read on dark).
  - This is a proposed addition to the style guide's "outside the game" section: shorts typography isn't covered yet.

Sources: [Rev: open caption font sizes](https://www.rev.com/blog/best-open-caption-font-sizes-for-videos-on-social-media) · [Blitzcut: TikTok caption size 2026](https://blitzcutai.com/blog/best-caption-size-tiktok-2026) · [Blitzcut: Shorts caption size](https://blitzcutai.com/blog/best-caption-size-youtube-shorts-2026) · [Opus: caption design & placement](https://www.opus.pro/blog/video-caption-design-placement) · [Kapwing: caption styles](https://www.kapwing.com/resources/social-media-captions-styles-a-complete-guide/) · [Pictory: TikTok captions (Aug 2026)](https://pictory.ai/blog/tiktok-captions) · [Opus: 13.5M clips](https://www.opus.pro/blog/video-editing-tips) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)

---

## 6. Tools and automation patterns

### 6.1 Framing: native vertical > crop-zoom > blurred fill

- No head-to-head data exists.
- Guidance consistently says full-frame vertical performs best, and empty or letterboxed space gets swiped. Crop in on the action; use a blurred background only when the edges carry essential information, and it "rarely has the same impact as a properly framed video".
- For a card game, a 16:9 board scaled to 1080 wide is only 608 px tall, so cards become unreadable. Centre-cropping a 16:9 board to 9:16 loses the hand and the opponent's row.
- **Best for this pipeline:** a **native portrait render from Unity** (a second camera or a 1080x1920 / 2160x3840 render target framed for portrait). Board in the middle band, hand near the bottom but above y ≈ 1250 if it carries meaning, opponent row near the top below y ≈ 290.
- **Fallback:** an animated crop-zoom that pans to the action. Blurred fill only for brief "whole board" context shots, and then scale the foreground larger than fit-width (e.g. 1300-1400 px wide, cropped).

Sources: [Eklipse: smart reframing vs centre crop](https://blog.eklipse.gg/basic-knowledge/smart-reframing-vs-center-crop-gaming-clips.html) · [Eklipse: vertical mistakes](https://blog.eklipse.gg/basic-knowledge/common-vertical-video-mistakes-streamers-fix.html) · [Descript: horizontal to vertical](https://www.descript.com/blog/article/how-to-make-horizontal-video-vertical) · [Imagine: TikTok aspect ratio](https://www.imagine.art/blogs/best-aspect-ratio-for-tiktok)

### 6.2 ffmpeg recipes

Crop-zoom from a 16:9 master (x is the crop's left edge; animate it with an expression or per-segment values):
```
ffmpeg -i in.mp4 -vf "crop=ih*9/16:ih:(iw-ih*9/16)/2:0,scale=1080:1920:flags=lanczos,setsar=1" ...
```

Blurred-fill background with an enlarged foreground:
```
-filter_complex "[0:v]split[a][b];
 [a]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,gblur=sigma=30,eq=brightness=-0.12:saturation=0.8[bg];
 [b]scale=1400:-2:flags=lanczos,crop=1080:ih[fg];
 [bg][fg]overlay=(W-w)/2:(H-h)/2,setsar=1[v]"
```

Two-pass loudness normalization (EBU R128 via `loudnorm`):
```
# pass 1: measure
ffmpeg -i mix.wav -af loudnorm=I=-14:TP=-1.5:LRA=11:print_format=json -f null -
# pass 2: apply measured values (linear mode)
ffmpeg -i mix.wav -af loudnorm=I=-14:TP=-1.5:LRA=11:measured_I=..:measured_TP=..:measured_LRA=..:measured_thresh=..:offset=..:linear=true -ar 48000 out.wav
```

Final encode for all three platforms (30 fps master):
```
ffmpeg -i comp.mov -i out.wav -map 0:v -map 1:a \
 -c:v libx264 -preset slow -profile:v high -level 4.2 -pix_fmt yuv420p \
 -crf 17 -maxrate 16M -bufsize 32M -g 15 -keyint_min 15 -sc_threshold 0 -bf 2 \
 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv \
 -c:a aac -b:a 320k -ar 48000 -ac 2 -movflags +faststart -shortest out.mp4
```
- `-g 15` follows YouTube's closed-GOP-at-half-frame-rate guidance (use `-g 30` for 60 fps).
- CRF 17 with a 16 Mbps cap stays well above every platform's ingest target and under TikTok's in-app file-size limits for clips under 60 s.
- Pre-sharpen slightly (`unsharp=5:5:0.5`) and keep fine 1-px detail and dark gradients out of text: every platform re-encodes to a much lower bitrate, and dark gradients band. A little grain (`noise=alls=2:allf=t`) hides banding on near-black backgrounds. **(heuristic, relevant to a dark game)**

Captions: generate **ASS subtitles** from Python (per-word `\k` karaoke timing, `\bord`, `\shad`, `\1c` / `\3c` colours, fonts loaded with `fontsdir=`) and burn them in with `-vf "subtitles=caps.ass:fontsdir=Fonts"`; `drawtext` suits simple static titles. For VO, get word-level timestamps from **faster-whisper / WhisperX** (`word_timestamps=True`) and map them straight to ASS events. Don't use platform auto-captions as the only captions: they are off by default for many viewers and can't be styled.

Sources: [YouTube recommended upload settings](https://support.google.com/youtube/answer/1722171?hl=en) · [ffmpeg filters documentation (loudnorm, subtitles, crop, gblur)](https://ffmpeg.org/ffmpeg-filters.html) · [OpenClip: loudness](https://openclip.app/learn/audio-normalization) · [Opus: caption design](https://www.opus.pro/blog/video-caption-design-placement)

### 6.3 Testing tools

- **Instagram Trial Reels:** test 2-3 hook variants of the same clip on non-followers before posting the winner to followers.
- **Hook A/B:** three openings of the same clip on different days (Opus).
- **UTM links:** e.g. `?utm_source=tiktok&utm_campaign=short_042` on the bio link to see Steam UTM traffic per platform (expect it to under-count).

Sources: [Instagram: trial reels](https://creators.instagram.com/blog/instagram-trial-reels) · [Opus: 13.5M clips](https://www.opus.pro/blog/video-editing-tips) · [howtomarketagame: seven tips](https://howtomarketagame.com/2022/02/07/seven-great-tips-for-marketing-your-indie-game-on-tiktok/)

---

## 7. Actionable defaults for the renderer

### Output
| Setting | Value |
|---|---|
| Resolution | **1080 x 1920**, SAR 1:1 (render internally at 2160x3840 and downscale with lanczos if the GPU allows) |
| Frame rate | **30 fps** constant (60 fps optional for very fast VFX; then `-g 30`, 12-16 Mbps) |
| Codec | H.264 High, level 4.2, yuv420p, BT.709 tagged, closed GOP = fps/2, 2 B-frames, `+faststart` |
| Rate control | CRF 17, maxrate 16 Mbps, bufsize 32 Mbps (≈ 12-16 Mbps actual) |
| Audio | AAC-LC, 48 kHz, stereo, 320 kbps |
| Loudness | **-14 LUFS integrated, -1.5 dBTP, LRA ≤ 11** (two-pass loudnorm) |
| Max file | < 250 MB (fits TikTok mobile limits); a 30 s clip at 16 Mbps ≈ 60 MB |

### Duration presets
| Preset | Length | Use |
|---|---|---|
| Payoff loop | **8-15 s** | Combo, board wipe, ritual fire, "this card is broken" |
| Standard | **15-30 s** (default 22 s) | Hook, setup, payoff, CTA |
| Devlog / explainer | **25-45 s** | "I'm making...", myth explainer, before/after |
| Hard ceiling | **59 s** | Never longer (Shorts Content ID block over 60 s; completion drops) |

### Timing
| Beat | Time |
|---|---|
| Hook text and hook image | **frame 0**, fully visible by 0.2 s; no fade from black, no logo |
| Topic understandable | by **1.5 s** |
| Visual change cadence | a cut, zoom, text change or VFX hit every **1.5-3 s** (never more than 4 s static) |
| Second hook / reset | around **5-7 s** |
| Payoff | before **60-70%** of runtime |
| CTA | last **3 s**, overlaid on live gameplay (variant B: 2 s end card) |
| Loop | last frame matches frame 0 (crossfade ≤ 3 frames or a hard cut on matched motion) |
| Speed ramps | 1.25-2x between beats, 1x (or 0.8x) on the payoff |

### Safe zones (1080x1920)
| Zone | Rectangle | Rule |
|---|---|---|
| **Text safe** (hook, captions, logo, CTA) | **x 120-888, y 288-1248** (768x960) | Plus: no text where x > 850 and y > 1150 |
| Hook title band | y **300-560** | Top of the text-safe zone, centred horizontally |
| Caption band | y **1000-1240** (or centred around y 900 if the action is low) | Lower-middle, never below 1248 |
| CTA block | centred, y **820-1180** | Inside the text-safe zone |
| Action-safe (focal gameplay) | x 60-960, y 160-1600 | Key card or number inside it, ideally centred near y 800-900 |
| Bleed | full 1080x1920 | Background and board can fill everything |

### Typography (Hecatomb style)
| Element | Font | Size | Treatment |
|---|---|---|---|
| Hook headline | Cinzel Bold | **96 px** (84-110), max 2 lines, ≤ 18 chars/line, 3-7 words | Bone `#E8DCC2`, Kiln Black `#141110` stroke **8 px**, shadow 0/4 px, blur 12, 60% black |
| Captions | Alegreya Sans ExtraBold/Black | **72 px** (64-80), max 2 lines | Bone, 6 px Kiln Black stroke + same shadow; active word Terracotta `#D9733F` (numbers/costs Votive Gold `#D9B45A`) |
| Caption chunking | | **1-3 words** per beat (punchy), **3-5** (explanatory) | Word-by-word highlight |
| CTA | Cinzel Bold "HECATOMB" **110 px** + Alegreya Sans Black "Wishlist on Steam" / "Free demo on Steam" **64 px** | | Same stroke and shadow; optional Steam glyph |
| Minimum anywhere | | **48 px** | |
| Text hold | ≥ **1.0 s**, ≈ **0.3 s/word + 0.5 s**; CTA ≥ **3 s** | | |

### Audio mix
- Original game music and SFX only by default (no licensed tracks).
- Music bed 8-10 dB under SFX hits.
- With VO: duck music 12-15 dB under the voice.
- No silent first frame; the first sound lands within 0.3 s.
- Master to -14 LUFS / -1.5 dBTP.

### Publishing checklist (outside the renderer)
- Same clean master to TikTok (business account, Steam link in bio), Shorts (search-keyword title, Related video set to the trailer) and Reels (≤ 5 hashtags, try Trial Reels first). Stagger by about 1 day.
- 2-3 posts a week, timed around beats (demo updates, Next Fest, release-date news, launch).
- Judge a format after **8-10 posts**; metrics: viewed-vs-swiped ≥ 70-80%, completion, comments. Repost flops with a new hook.

---

## 8. Top 10 recommendations

1. **Render native portrait from Unity** instead of cropping 16:9. *(Pipeline decision, December 2026: not done. Takes record at 3840x2160 and crop a 1215x2160 slice, which stays sharp at 1080x1920, and the "band" layout shows the board slightly wider. A native portrait camera would need a second board layout for a 9:16 screen. Revisit if crops prove too tight.)* A card board scaled or letterboxed into 9:16 is unreadable, and blurred fill underperforms full-frame.
2. **Frame 0 is the hook:** payoff image plus a 3-7 word Cinzel headline, no logo or fade. Understandable in under 1.5 s, readable with sound off.
3. **Sell the non-generic part.** Deckbuilders show genre fatigue: lead with sacrifice, offerings, gods and the Styx (theme plus a visible payoff), not with "a roguelike deckbuilder".
4. **Default to 12-30 s, never over 59 s**, with a visual change every 1.5-3 s and a seamless loop back to frame 0.
5. **Only original audio.** The game's own music and SFX at -14 LUFS / -1.5 dBTP. This avoids business-account music limits and Shorts' Content ID block (keep the soundtrack off Content ID).
6. **Keep every word inside x 120-888, y 288-1248**, and out of the bottom-right button column.
7. **End with a CTA of name + "Wishlist / Free demo on Steam" for 3 s**, overlaid on the looping gameplay, plus a question to drive comments ("Which god would you sacrifice to?").
8. **Post the same clean master natively to all three**, 2-3 times a week, staggered a day. Never repost watermarked files. Weight YouTube Shorts and Instagram as heavily as TikTok for a niche, hardcore-leaning genre.
9. **Rotate proven formats:** payoff loop, "this card is broken", devlog "I'm making a game where...", before/after (hard cut), myth explainer, reply-to-comment, A/B "which design?". Make more of whatever hits.
10. **Expect 0.1-0.5% view-to-wishlist and mostly flops.** Judge formats on retention after 8-10 posts, and cluster posting around the demo, Next Fest and the February 2027 launch, where short-form "kindling" actually lights Steam's algorithm.
