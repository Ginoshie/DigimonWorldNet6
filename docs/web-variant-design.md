# Website variant of DW1 Tool

`Frontend.Web` is a website with the parts of the desktop app that do not need an emulator, hosted for free on Cloudflare Pages.

| Address | Content |
| --- | --- |
| `/` | Evolution calculator, arranged like the desktop app: the stats and the button on the left, Jijimon and the two images on the right. Jijimon starts out looking at the stats and turns to the right with the result; up to 990px everything is below each other with Jijimon on top, always looking right. Calculating brings the images into view, or Jijimon when there is no evolution to show. Jijimon and its text box are as wide as the two images (`--outcome`). The historic evolutions are below it, in a column per stage, with one group of equally wide buttons under them: a row that selects all of a stage, a row that clears a stage, and below them all and none. Both are centered |
| `/evolutions` | Evolution tree: on top the list to pick your Digimon with the tree with names under it, and to the right of them Gabumon, with its text box on its left. The tree follows the columns of the table: your Digimon is right above its own icon, and with six evolutions the others are right above the first. Below that, as wide as the tree and Gabumon together, and with bands that run on to the black edges, a table with a row per stat: the input of the user, and next to it what every evolution needs. Only the inputs look like a field, green is met, and a cell without a requirement is empty. The names in the table are in tooltips. The special evolutions are a list with their text below it, in their own part at the bottom of the page. That part is as high for every Digimon, also for one without special evolutions. The historic evolutions are not on this page, as in the desktop app: they only decide which evolution wins. Below 991 pixels the tree goes under Gabumon, in the middle and in the same place for every Digimon |
| `/training` | Training: your Digimon with the food and below it the upgrades, Kabuterimon next to them and just as high, then a table with a row per training of the Green Gym, and the total at the bottom. On a monitor the rows of the table grow, so the page is filled. The user fills in everything. The stats are those of the calculator. The table has colored names and gains: green when the type of the Digimon gets more from it, red when it gets less. Kabuterimon is always as high as his text box (`--height` in `app.css`, where the text must fit at every width). Below 1271 pixels he is on top, and on a phone every training is a block with the names of the columns in it. Below the total is the next move from training brains. The user ticks the moves that the Digimon knows in the list below it, which keeps its height on a monitor; they are saved with the rest of the data |
| `/wiki` | Digi-Wiki: on the left the list of all 20 topics (`WikiTopics.razor`), below a header per chapter that looks like the headers of the technique list in the desktop app. Shellmon is on the right. The topics are buttons, and the one of the topic you are on stays pressed in. On a narrow screen they are below Shellmon. The blue line separates the two |
| `/wiki/{slug}` | One topic, with the same list on the left, and on the right Shellmon, who tells the text of the topic. Below Shellmon is a box with the links, and to the right of it one or two images: the arrangement of the desktop app. Every topic has the same layout, so nothing moves when you go to another one: on a monitor the list and the topic are each in the middle of the screen, the text box is as high as the longest text needs, and so is the row below it. There is no visible title: the list shows the topic. As in the desktop app, the rest is hidden: Shellmon tells about an image or food item after a click on it, and the shell facts after a click on Shellmon. Only the start page hints at that. A book button in the text box brings back the text of the topic. A narrow screen has no list here: it has a button back to all topics above Shellmon, between the ones to the previous and next topic. On a phone everything is below each other, with the box with the links always at the bottom |
| `/about` | About & Credits: the texts of the window with that name in the desktop app (`AboutText`). The version is the one of the website. A section has a button for every version, the lowest on the left, that slides its release notes open below the buttons, one version at a time. The version on top in `Frontend.Web/ReleaseNotes.cs` is also the version number of the site, apart from the one of the desktop app. Only add one when the owner asks for a new version, not for every `Website CD`. The notes have the style of those of the desktop app and link to the discussion of that version. Make that discussion first (category General, titled `DW1 Tool Website <version>`, with the same text), because its number goes in `ReleaseNotes.cs`. The last button of the menu opens it, with the player of the game as icon |

The calculator, the tree and the trainings share the same input: game version (Original or Vice, with the Myotismon and Panjyamon patches), Digimon and stats. The first two also share the historic evolutions. The input is saved in the visitor's browser.

**Not in scope. Do not build these:**

- Emulator link, Tamer Vision and cheat sheet: a browser cannot read the memory of another program.
- Music player: 199 MB of copyrighted music.
- A backend, API, database, login, analytics or cookies.
- The typing animation and the sounds of the desktop app.
- Changes to how the desktop app looks or works.

## Decisions

| Decision | Why |
| --- | --- |
| **Blazor WebAssembly, standalone, .NET 10** | Runs the existing C# engine in the browser, so there is one set of evolution rules. A rewrite in JavaScript would be a second one. |
| **Not Blazor Server, and no API for the game data** | The engine keeps static state (`Session.HistoricEvolutions`, `UserConfigurationManager`). On a server all visitors would share it. In WebAssembly every tab has its own copy. |
| **Cloudflare Pages, Free plan** | Except for the contact form only static files are needed, and the owner picks the name in the address (`dw1tool.pages.dev`). HTTPS is included. Up to 20,000 files of at most 25 MB each ([limits](https://developers.cloudflare.com/pages/platform/limits/)); the site has about 500 files, the largest about 5 MB. It was on Azure Static Web Apps before, where the address is random. |
| **Reference `Frontend.Common`, never `Frontend.WPF`** | Every frontend uses the same backend and the same shared texts and lists. A frontend project holds only its own screens. |
| **Copy images and the font from `Frontend.Common` at build time** | One copy in the repo. The published site is about 60 MB; a visitor only downloads the images on the screen. |
| **Style of the desktop app, layout of a website** | Same images, colors, borders, font and labels, but no copy of the app window. |
| **Static `TamerStorage`, no services or DI** | The convention of this repo. |
| **Own GitHub Actions workflows** | The website and the desktop app are released apart from each other. |

The first visit downloads about 2.7 MB of framework when compressed, plus about 3 MB of images for the calculator.

## Rules

- Take only the style and the content from the desktop app, not the layout. The exception is the calculator, which has a similar arrangement. Style: colors, borders and the font from `Frontend.WPF/ResourceDictionaries`, and the same labels and icons. The header has the dark color of the text boxes in the app; the blue border runs around the content, and its corners are T joints (`.frame`). The layout is that of a website and has to work from 360 px wide to a large monitor without scrolling sideways. Let grids wrap by themselves where possible, instead of adding a breakpoint.
- Every page has the same content width, `--content` in `app.css`: 1188 px, the six evolutions of the Evolution Tree next to each other. The border sits right around it. On a smaller screen the content shrinks, with the border 20 px from the sides. On a phone the border is against the edge of the screen.
- No page scrolls, in either direction, in a maximized window on a screen of 2560 x 1440 (or 3840 x 2160 at 150%): about 1260 px high, without the bars of the browser and Windows. Check the longest ones after a change: the tree of Agumon and the topic Lifespan. There is no footer for that reason. A smaller screen may scroll down.
- Wiki pictures: all are in boxes of the same width and height, and are never cut off: a dark background fills what is left. A wide picture (`IsWide` in `WikiCatalog`: formulas, tables, bars) has the space of two. On a phone every box is as wide as the page.
- The content of a page is in the middle of the border, in both directions. What the visitor uses to switch stays in place: on the tree page every Digimon takes the same height, and the list of topics in the wiki does not move with the length of the topic.
- Content in two parts (calculator and historic evolutions, tree and special evolutions, topics and topic) is two elements with the class `pane` directly in `main`. Each has its own black edge, and the blue line between them is the background of the frame. On a phone, Shellmon and the topics are one part, without that line. Do not draw a line inside a pane: with a scaled screen its corners do not fit.
- Titles are yellow text (`--title`), like `DefaultTitleStyle` in the desktop app.
- A narrator (a Digimon with its text box, `Narrator.razor`) has the same size on every page: as wide as the two images of the calculator (`--outcome`), a text box of the same minimum height, and the Digimon as high as the text box. On a phone every Digimon is above its text box, and all of them are equally high and start at the same height, except on the page of a topic, which has its buttons above Shellmon. On the page for an unknown address it is Nanimon, who also tells the errors in the desktop app.
- A pressed button, also the one of the current page or topic, only differs in its borders: the background and the text keep their color.
- Every tooltip is a `data-tip` on the element itself, not on the cell around it: then it has the blue style and hangs right below the element. Never `title`, that gives the tooltip of the browser.
- The buttons of one group (menu, topics, links, buttons under the historic evolutions) always have exactly the same width and height, also when a name needs two lines.
- Inside the border around the content, only the text box of a narrator (`.speech`) and the links of a wiki topic (`.more`) have the blue border, as in the desktop app. Nothing else gets a border or background to group it: no sections or cards. Space does that. The table of the evolution tree has colored cells: green for a requirement that is met, and for the name and score of the winning evolution. Tables and lists have a darker band on every other row.
- A page that the menu links to has no visible title, because the menu already shows it. Keep the `h1` with the class `visually-hidden`, for screen readers. The menu links look like the buttons of the app, and the one of the current page is pressed in. From 991 px on, the whole header is one row, with the long names on two lines. On a phone the menu has three buttons with two below them.
- Plain text is normal. Only the titles, the menu and the buttons are bold. Text that explains something (`p`) and the lists of About & Credits are 1 point larger.
- The scrollbar is the one of the desktop app (`DefaultScrollBarStyle.xaml`): no arrows, because Chrome does not let a site style those in the list of a dropdown. Phones keep their own.
- A click on a wiki picture glides up to the text (`js/scroll.js`), so the visitor sees where the page goes.
- A button of the menu slides the page out and the new one in, from the side the button is on (`js/slide.js`, with a view transition). Other links, and a browser that does not know view transitions, switch at once.
- The text of the release notes starts on the left, with the block in the middle. When lines wrap, `js/center.js` moves it by the space that is left next to the longest line; CSS cannot do that.
- The yellow outline only shows for a visitor who goes through the page with the Tab key. A browser also shows `:focus-visible` on a clicked input or dropdown, so `js/focus.js` keeps track of what was used last. A selected historic evolution only gets its full color, like in the desktop app.
- Below 991 px wide (tablet and phone) everything you can press is at least 44 px high, and the text in an input is 16 px, because an iPhone zooms in on smaller text. The stats of the calculator are in two columns. The stages of the historic evolutions, each with its own buttons for all and none, and the special evolutions fold open and shut (`Fold.razor`). They start shut, and the button shows how many there are.
- Nothing may depend on hovering or on guessing that an image can be clicked: a phone has no mouse. Show the text instead.
- Where a text of the desktop app explains its window ("to the left of me"), the page has its own text.
- No inline styles or scripts and nothing from another site: the security policy blocks them. See Security.
- Evolution data, rules and texts come from `Frontend.Common` and the engine. If the website needs something that is only in `Frontend.WPF`, move it to `Frontend.Common` instead of copying it.
- Do not use `Session.UserDigimon` or view models that need `SynchronizationContext.Current`, which is null in the browser.
- After every change to `TamerStorage.Current`, call `TamerStorage.SaveAsync`. It also passes the data on to the engine and raises `Changed`, on which the pages redraw.
- Use relative addresses without a leading slash (`Images/…`, `wiki/…`), in the exact case.
- A build proves little: missing images, trimmed code and types the browser does not support only show in a published build in a browser.

## Digimon pictures

The website shows the copies in `Frontend.Common/Images/Web/Digimon`: WebP, quality 90, at most 800 pixels on the longest side. All of them together are 5 MB, the originals in `Images/Digimon` are 30 MB. A new or changed Digimon picture needs such a copy, with the same name in the same case; any image editor that saves WebP can make it. A test fails when the copy of a Digimon is missing, but not when it is outdated.

## Menu icons

The icons in the menu move like in the desktop app: while the mouse is over the button, and on a phone or tablet once on the page you open. `Frontend.Common/Images/Web/Menu` has one image per button: the still icon and then the 24 frames of `Images/Icons/Menu/Animations`, each in a square of 96 pixels with an edge of at least 2. When those frames change, make that image again. The player hops with CSS only: `tamer.png` is `Images/Icons/Map/tamer-icon.png`, upscaled once with Scale2x (rounder corners, the same drawing) and then 3 times as large.

## Installing and offline use

A visitor can install the site from the browser: "Install app" on Android, **Share**, **Add to Home Screen** on an iPhone. It then opens without the bars of the browser, and also works without a connection.

| File in `wwwroot` | Does |
| --- | --- |
| `manifest.webmanifest` | Name, colors and icons of the installed app. The icons are `Frontend.Common/Images/Web/AppIcons`, cut square from `app-icon.jpg` |
| `service-worker.published.js` | Becomes `service-worker.js` in a published site. Stores the files and answers from them |
| `service-worker.js` | The one for `dotnet run`. Does nothing, so a change is always visible |
| `js/offline.js` | Starts the worker and reloads the page when it has a new version |

- At install it downloads the program, style, font, all Digimon pictures, the small Digimon icons and the icons of the menu: about 200 files, 14 MB, about 8 MB compressed. All other images are only stored after the visitor has seen them, because together they are about 40 MB. Offline, one that was never on the screen is missing.
- The installed app works completely offline: `offline.js` asks the worker for all images (`download-images`) after the installation and every time the app opens. What is stored already is skipped, so this also finishes an interrupted download and gets the changed images of a new version. Only the contact form needs a connection.
- The build writes the list of files with their hashes in `service-worker-assets.js`. Every file is stored under its hash, so a release only downloads what changed.
- A new version is downloaded in the background, and then the page reloads by itself: at once when the visitor did not click, type or scroll yet, otherwise when they go to another page. So the first page after a release is still the old one for a moment. During the download, a box in the corner with the hopping player says so (`#new-version` in `index.html`).
- `index.html` is stored with its security headers, and stored again for every version. That is why a change in `_headers` alone also arrives.
- The browser pane of the Claude app cannot start a service worker, not even an empty one. Test in a normal browser, with a published build on localhost.

**Removing a broken service worker.** Taking the file away is not enough: Cloudflare then answers with the index page, and the old worker stays on the devices. Release this as `service-worker.published.js`, and keep it online until everybody has visited the site again:

```js
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil((async () => {
    await caches.delete('files');
    await self.registration.unregister();
    (await self.clients.matchAll({ type: 'window' })).forEach(client => client.navigate(client.url));
})()));
```

Take the script `js/offline.js` out of `index.html` in the same release, or the worker is registered again. The numbers the visitor filled in stay, they are in another storage. On one device: remove the data of the site in the settings of the browser.

## Security

There is no database or login, and the only server code is the one of the contact form. What the visitor fills in never leaves the browser, except a message they send.

**Contact form**

The button "Send e-mail" on `/about` opens it (`ContactForm.razor`). `functions/api/contact.js` runs on Cloudflare as a [Pages Function](https://developers.cloudflare.com/pages/functions/) and mails the message with [Resend](https://resend.com).

- [Turnstile](https://developers.cloudflare.com/turnstile/) checks that the visitor is not a bot. The server code asks Cloudflare whether the check is real, so skipping the form does not help. A check works once, for five minutes. It runs in the background: its box only shows up when the visitor has to do something.
- The address and the subject are fixed in the server code, so it cannot send mail to anybody else. The message is sent as plain text, and the server code checks the length of every field again.
- The secret keys are only in the Pages project at Cloudflare: `TURNSTILE_SECRET_KEY` and `RESEND_API_KEY`. The site key in `js/captcha.js` is public.
- Resend only sends to the address of its own account without a domain, so that account must have the address in `contact.js`. The free plan sends 100 messages per day.
- `js/captcha.js` loads the script of Turnstile when the form opens, so the other visitors never get it. The security policy allows `challenges.cloudflare.com` for it.
- With `dotnet run` there is no server code, so sending always fails there.

**In the code**

- `wwwroot/_headers` makes Cloudflare send security headers with every file ([syntax](https://developers.cloudflare.com/pages/configuration/headers/)). The Content-Security-Policy only allows files of the site itself. Other sites cannot show the site in a frame or embed its images.
- Blazor writes one inline script in `index.html` (the import map), which differs per build. `set-script-hash.sh` puts its hash in the policy after publishing. "Website CD" does this; a manual deploy without it gives a site that does not start.
- `dotnet run` does not send these headers. After a change that could be blocked, test a published build on a server that does.
- `TamerStorage` repairs saved data that is out of range or damaged.
- The workflows only have read access to the repo. The Cloudflare token is a repository secret and can only change Pages projects.

**DDoS**

This cannot be solved in the code, because the traffic arrives at Cloudflare and not at the app. Static files are free and unlimited. Only a call to `/api/contact` counts, and on the Free plan that stops at 100,000 per day without costs. The rest of the site keeps working then.

## Pipelines

| Workflow | Starts | Does |
| --- | --- | --- |
| `web-release.yml` "Website CD" | By hand, from the Actions tab | Tests the shared code and the website, publishes it, fills in the security policy, checks the files, and puts the result online with the server code of the same commit |

There is no separate CI workflow. The desktop app (`release.yml`) and the Android app (in the repository `DW1Tool-Android`) have their own.

## First release: steps for the owner

Only needed once.

1. Make a free account on [dash.cloudflare.com](https://dash.cloudflare.com). Do not connect GitHub and do not make a project: `Website CD` makes the Pages project `dw1tool` in the first release.
2. In the dashboard, open **Settings**, **Access management**, **Account API tokens** and create a token with only this permission: **Cloudflare Pages**, **Edit**. Copy the account ID too: search for `Copy account ID` in **Quick search**.
3. On GitHub: repo **Settings**, **Secrets and variables**, **Actions**, **New repository secret**. Add `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID`. Never put the token in a file.
4. Push the change, open the **Actions** tab, choose **Website CD** and run it on `main`.
5. Open `https://dw1tool.pages.dev`. When somebody else has that name, Cloudflare adds characters to it: the dashboard shows the real address under **Compute**, **Workers & Pages**.

For the contact form, before the first release that has it:

1. In the dashboard of Cloudflare, open **Turnstile** and add a widget for the hostname `dw1tool.pages.dev`, mode **Managed**. Put the site key in `js/captcha.js`.
2. Make a free account on [resend.com](https://resend.com) with the address in `functions/api/contact.js`, and an API key that can only send.
3. In the Pages project `dw1tool`: **Settings**, **Variables and Secrets**. Add `TURNSTILE_SECRET_KEY` and `RESEND_API_KEY`, both encrypted. They work from the next release on.

Check after the first deploy, with the network tab of the browser:

- Opening `/wiki/hungry` directly works, also after a reload.
- `_framework/*.wasm` files have `content-encoding: br` or `gzip`, and `cache-control` with `max-age=0`: `js/start.js` and `_headers` let the browser check them on every visit.
- `/` has `cache-control` with `max-age=0` and a `content-security-policy` with a real hash, not `IMPORTMAP`. The console shows no blocked files.
- After a second visit the site opens without a connection, and a phone offers to install it.
- `/robots.txt` shows the text file. It lets search engines index the whole site.

Be aware that the site shows Digimon art and guide links to everyone. The desktop app already ships the same art, but a public site is more visible to the rights holder. The site itself does not say that it is an unofficial fan site.

## Known traps

| Symptom | Cause |
| --- | --- |
| The site stays on "Loading" for one visitor, the console mentions `integrity` | In the first seconds after a release Cloudflare can answer with the index page for a new file. The browser may never keep that without checking: no `immutable` for `_framework` in `_headers`, and `js/start.js` overrules the `force-cache` of Blazor (`BlazorCacheBootResources` does not, in .NET 10). `js/start.js` tries a file again for 10 seconds. Only the files of the runtime itself (`dotnet*.js`) cannot be tried again, so then it reloads the page after 3 seconds, at most 5 times. |
| A click on a link or button does nothing now and then, it only looks pressed | The mouse moved a little during the click, so the browser started to drag the link or its image and sent no click. `js/drag.js` stops that. |
| Images or font missing with `dotnet run`, fine when published | The development server returns an empty file for linked content. That is why `CopySharedAssets` in the `.csproj` makes real copies in `wwwroot`, which git ignores. |
| The local site stays on "Loading 0%", `dotnet.<hash>.js` gives a 404 | The solution was built or tested while `dotnet run` was running, which replaced its files. Restart `dotnet run`. |
| With `dotnet watch`, changed elements lose their style, or clicking them does nothing | Hot reload applied the change to a `.razor` file wrongly (seen with buttons in a `@foreach`, which lost all their attributes). Press Ctrl+R in the `dotnet watch` window and reload the page. |
| The site stays on "Loading", the console mentions Content Security Policy | The hash of the import map is missing or wrong. Run `set-script-hash.sh` on the published `wwwroot`. |
| After a release the site is still the old one | The service worker shows the stored version until the new one is downloaded and the visitor goes to another page. See Installing and offline use. |
| The published site never works offline | `service-worker.js` is the one for development. The path in the `ServiceWorker` item of the `.csproj` must have a backslash, or the build silently skips it. `Website CD` checks this. |
| Old files in the published folder | `dotnet publish` does not empty the output folder. Use a new one. |
| A list does not change with the game version | Blazor skips a child component whose parameters did not change. That is why the version is a parameter of `TamerForm`, `DigimonSelect` and `HistoricEvolutionPicker`. |
| Works in debug, fails when published | Trimming. Use the generated `TamerDataJsonContext` for JSON, no reflection. |
| An icon is huge or a tall rectangle on an iPhone, fine everywhere else | Its size is only a width with an `aspect-ratio`, or a share of its container. Every browser on an iPhone works that out differently inside a grid or table. Give icons a width and a height in pixels, like `--size` of `.icon-button`. |
| Image works locally, not on Cloudflare | Upper and lower case differ. Cloudflare answers with `index.html` and status 200 for a file that does not exist, so there is no 404. Do not add a `404.html`: that turns this off, and then opening `/wiki/hungry` directly fails. |
| Note about the `wasm-tools` workload when publishing | A recommendation, not an error. The workload is not needed. |