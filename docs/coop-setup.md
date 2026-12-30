# Setting up online play

For the owner of the game, once. About ten minutes. Your friend doesn't do any of this: they just run the game you send them.

Playing alone needs none of it, and never goes online.

## What to do

1. **Get the latest version and open the project in Unity.** The first time takes a few minutes longer, because Unity downloads the
   online packages. Wait until it settles. If the bottom line shows red errors, stop and ask.
2. **Check you're signed in.** Unity Hub, top left. Use the Unity account you already have.
3. **Link the project.** In Unity: *Edit > Project Settings > Services*. Choose *Create a new cloud project*, pick your organization
   (there is normally just one, with your name), and press *Create new cloud project and link to Unity project*. When it's done the
   page shows a project ID. Save the project (*File > Save Project*).
4. **Switch on Relay.** Go to https://cloud.unity.com and sign in with the same account. Make sure your new project is the one chosen.
   In the *Products* tab at the side, under *Gaming Services > Multiplayer*, find *Relay* and press *Launch*. Follow the
   steps it shows. You can skip anything about installing packages or writing code: that's done. If there is a switch for Relay,
   leave it **On**.
5. **Make a new build** and send it to your friend. The link to your project is stored inside the build, so older builds won't work online.

There is nothing to copy, no key and no password to paste anywhere. Don't send any to anyone either.

## Does it cost anything, or need a card?

- It's free for what you're doing. Unity charges nothing until an average of 50 people are connected at once over the month, and it
  includes 3 GB of data a month for each of those people, up to 150 GB. An hour of two friends playing should use well under 200 MB.
- **A card is probably not needed.** Unity says some of its services ask for one when you switch them on and others don't, and its
  own answers list Relay among those that don't. That answer is a few years old, and I found nothing newer that says it outright.
  If the page does ask for a card, stop there and decide whether you want to: nothing else depends on it.
- If you never add a card, Unity's rule for going over the free amount is to switch the service off, not to send a bill.

## If it doesn't work

| The game says | Usually means |
|---|---|
| Online play isn't set up for this copy of the game | Step 3 or 4 was missed, or the build is older than step 3 |
| No ship has that code | Mistyped, or the host has stopped. Codes stop working when the host leaves |
| You have different versions of the game | Send your friend the same build you're running |
| Can't get online | No internet, or a firewall is blocking the game. Windows may ask the first time: say yes |

## Is there a way with no setup at all?

Not one that works as well. What was looked at:

- **Connecting straight to your address.** Built in already, for testing on one PC or one home network. Between two homes it usually
  means changing settings on your router, and with some internet providers it can't work at all.
- **A private network app such as Tailscale or ZeroTier.** No Unity setup and it works well, using the direct connection above. But
  you and your friend would both have to install it and sign in, so it's more work for two people instead of a little for one.
- **Steam.** Friends could invite each other, but it costs $100 to register a game, and both of you need Steam running.
- **Epic, Photon and similar.** They all need an account and a project on their website too, so nothing is gained.

So the steps above are the least work overall: ten minutes, once, by one person.

## Trying it with no setup

Two copies on one PC, or two PCs in one house. (Trying out what isn't finished: add `-try fishing,shark,island,cave`, any of them, the same on both sides; in the editor, tick them under **Ahoy > Try** before Play.) Start one game with `-host` and the other with `-join 127.0.0.1` (the same PC) or
`-join` and the address the first one shows. In the Unity editor, press Play and use the menu *Ahoy > Play together*.

For two windows side by side on one PC, start the game twice from a command window in its folder:

    Ahoy.exe -screen-fullscreen 0 -screen-width 960 -screen-height 540 -host
    Ahoy.exe -screen-fullscreen 0 -screen-width 960 -screen-height 540 -join 127.0.0.1

Both keep running whichever one you click on. The first one's screen says when the other is in; press Start there.

## Where this comes from

Unity's own pages: [linking a project](https://docs.unity3d.com/Manual/SettingUpProjectServices.html),
[starting with Relay](https://docs.unity.com/ugs/en-us/manual/relay/manual/get-started),
[prices](https://unity.com/products/gaming-services/pricing),
[billing](https://docs.unity.com/en-us/services/pricing-and-billing), and the older
[answers about cards](https://discussions.unity.com/t/unity-gaming-services-billing-faqs/884845). They were read through search results
in December 2026, not on the pages themselves, and nobody has clicked through the steps for this project yet, so a button may have a
slightly different name.
