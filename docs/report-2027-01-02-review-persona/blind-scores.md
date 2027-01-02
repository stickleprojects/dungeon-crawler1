# Blind scores

A fresh agent scored every review without knowing which setup wrote it. R numbers were shuffled; this is the key.

## #168

R1 = script, R2 = fresh, no persona, R3 = code review, no persona, R4 = code review, persona 1, R5 = fresh, persona 2, R6 = developer, no persona, R7 = fresh, persona 1, R8 = developer, persona 1

R1 HIT: 3, 4, 6, 7 | NEAR: 2, 9 | extra: 7 | checked: 5/0/0
- 3 HIT: lists "press CONTINUE" as a repeated literal at FixtureJourneyTests.cs:108.
- 4 HIT: "parses text inside a test" for the test that holds line 48.
- 6 HIT: lists each journey name as a repeated literal at JourneyCommandTests.cs:65.
- 7 HIT: "only asserts something came back" for this test.
- 2 NEAR: flags line 91, but only for the repeated "planted" literal.
- 9 NEAR: flags PotionChestJourney.cs:13, but for the repeated literal, not the name `Word`.

R2 HIT: 6 | NEAR: 3, 4 | extra: 13 | checked: 5/0/0
- 6 HIT: says journey words are literals in both the classes and the tests, and should be defined once.
- 3 NEAR: same test, but about asserting only the step name, not about using a constant.
- 4 NEAR: same settings checks, but asks to split the test, not to parse into a typed object.

R3 HIT: none | NEAR: none | extra: 7 | checked: 5/0/0

R4 HIT: none | NEAR: none | extra: 8 | checked: 5/0/0

R5 HIT: 2, 4, 6, 7, 9, 10 | NEAR: 1, 3, 5, 12, 14, 15 | extra: 38 | checked: 5/0/0
- 2 HIT: S25 asks what differs between `true` and `false` in this test, and wants two named tests with the reason checked.
- 4 HIT: F9 says the settings are picked out field by field and should be read once into a typed value.
- 6 HIT: F8 says journey names are retyped, and the tests should take the set of journeys from the code.
- 7 HIT: S24 says `NotEmpty` passes on any text and the content should be checked.
- 9 HIT: S1 says `Word` is unclear, as it is the command-line and folder name.
- 10 HIT: F2 says nothing checks that a potion dropped, so healing is blamed.
- 1 NEAR: S1 questions `IJourney.Word`, but not the test's parameter; at line 23 it questions only `Walk`.
- 3 NEAR: F6 covers the same test, but its point is the weak assertion.
- 5 NEAR: S21 faults the `PointerSwallowingGame` summary, not the name, and marks `OpenSwallowingGame` clear.
- 12 NEAR: S8 asks why `LevelsStarted` is counted two ways, not that its earlier value be verified.
- 14 NEAR: S18 covers line 35 and an existing step log, but not a crash on an existing folder.
- 15 NEAR: S18 says the folder is created in a hidden way, not that the combined path is unsaved.

R6 HIT: none | NEAR: none | extra: 11 | checked: 4/0/1

R7 HIT: 6, 7, 9, 10 | NEAR: 1, 3, 4, 13 | extra: 22 | checked: 5/0/0
- 6 HIT: finding 14 names the expected journey list in `JourneyCommandTests` as retyped by hand.
- 7 HIT: finding 20 says the test checks only `NotEmpty` and should check the content.
- 9 HIT: finding 15 says `Word` gives only the form, not that it is the journey's name.
- 10 HIT: finding 5 says the chest step must require a potion on the floor.
- 1 NEAR: finding 15 covers `IJourney.Word` and the test's `Walk`, but not the test's parameter.
- 3 NEAR: finding 3 covers the same test, but its point is the weak assertion.
- 4 NEAR: finding 20 covers the same settings checks, but asks to split the test.
- 13 NEAR: finding 6 covers the same `MapName == map` check, but says it cannot fail on a one-level list.

R8 HIT: 6, 9, 10 | NEAR: 1, 2, 3, 5 | extra: 19 | checked: 5/0/0
- 6 HIT: finding 13 cites line 65 and says the tests should take the journeys from the one list.
- 9 HIT: finding 16 says `Word` does not say it is the journey's name and folder.
- 10 HIT: finding 7 says the chest step must require that a potion dropped.
- 1 NEAR: finding 16 covers `IJourney.Word`, but not the test's parameter.
- 2 NEAR: finding 6 covers the same test, but its point is that the picture error's cause is unchecked.
- 3 NEAR: finding 5 covers the same test, but its point is the weak assertion.
- 5 NEAR: finding 16 faults the `PointerSwallowingGame` summary, not the name "swallowing".

## #18

R1 = developer, persona 1, R2 = fresh, no persona, R3 = fresh, persona 2, R4 = fresh, persona 1, R5 = script, R6 = code review, persona 1, R7 = code review, no persona, R8 = developer, no persona

R1 HIT: 2 | NEAR: 6, 8 | extra: 31 | checked: 5/0/0
- HIT 2: finding 8 says `Anim.cs:71` treats any non-hero as a banshee, which is the owner's "more than 2 options" point. The Sin part is not raised.
- NEAR 6: same line (`Hud.cs:149-150`), but about unknown weapons getting the fireball icon, not about moving colours and icons onto the weapon.
- NEAR 8: `RadiusOf` treats any non-chest as a character. It does not say the size belongs with the model.

R2 HIT: none | NEAR: none | extra: 14 | checked: 5/0/0

R3 HIT: 2 | NEAR: 1, 6, 7, 8 | extra: 67 | checked: 5/0/0
- HIT 2: S8 says a new kind silently becomes a banshee at `Anim.cs:71`. The Sin part is not raised.
- NEAR 1: F9 reports `360f` typed twice at `Anim.cs:22-23`, but marks `HalfTurnDegrees` on line 24 "clear".
- NEAR 6: S5 is on the same line, but about the fireball icon fallback, not where the data should live.
- NEAR 7: S7 is on the same loop, but asks why only the first living banshee is shown, not why LINQ is not used.
- NEAR 8: S8 to S10 cover the radius comments and the default kind, not keeping the radii with the model.

R4 HIT: 2 | NEAR: 6, 8 | extra: 34 | checked: 5/0/0
- HIT 2: finding 8 says a new enemy kind would use banshee sprites at `Anim.cs:71`. The Sin part is not raised.
- NEAR 6: same line, but about a third weapon showing the fireball icon, not about who should hold the colours and icons.
- NEAR 8: an unlisted kind silently gets the character radius. It does not say the size belongs with the model.

R5 HIT: none | NEAR: none | extra: 2 | checked: 1/0/1

R6 HIT: none | NEAR: 8 | extra: 11 | checked: 5/0/0
- NEAR 8: same place (`ShadowCasters.cs:19`), but about the comment describing the radius effect backwards.

R7 HIT: none | NEAR: 8 | extra: 12 | checked: 5/0/0
- NEAR 8: same place (`ShadowCasters.cs:19`), but about the comment describing the radius effect backwards.

R8 HIT: 4 | NEAR: 1 | extra: 20 | checked: 3/0/2
- HIT 4: item 3 names `Oxf` at `Camera.cs:26` as an unclear name to rename. It does not ask whether the field is still needed.
- NEAR 1: item 11 asks for `FullTurnDegrees` instead of a second `360f` at `Anim.cs:22`, not for deriving the half turn on line 24.

## #10

R1 = fresh, persona 2, R2 = fresh, no persona, R3 = fresh, persona 1, R4 = script

R1 HIT: 6, 7, 9, 11, 15 | NEAR: 1, 5, 8, 10, 12, 13, 14, 16 | extra: 31 | checked: 5/0/0
- 6 HIT: S7 asks what 2147483650 is at line 36, explains it as gid 2 with the top flip bit set, and wants the link visible in the test.
- 7 HIT: S7 names line 43 for unexplained gids and wants the link from tile id to gid visible.
- 9 HIT: S10 covers lines 67-80, saying only the exception type is checked and not the stated reason.
- 11 HIT: S9 says nothing in the test shows that letters are "parsed once".
- 15 HIT: S8 covers lines 51-53, asking what the unnamed item ids are (1 is the sword).
- 1 NEAR: F14 is on the same test, but about weak border and start checks, not loading from file or ignoring size.
- 5 NEAR: S7 asks why cell 2 gives 2.5, but as a gid mapping question, not that the test fails to prove the property is used.
- 8 NEAR: F9 is on the same lines, but about the torch lying outside the map, not the fragile conversion.
- 10 NEAR: S10 includes line 86, but asks only for a check on the error, not about the reused torch setup.
- 12 NEAR: F15 is on the same test, but about dropped look and chest hit point checks, not `HeroHp` changing.
- 13 NEAR: S8 is on the same test, but about unnamed ids, not the test's purpose.
- 14 NEAR: S8 lists line 41, but for the item id, not for equip belonging to the hero.
- 16 NEAR: S8 is on the same test, but about item ids, not what the hash covers.

R2 HIT: none | NEAR: none | extra: 13 | checked: 5/0/0

R3 HIT: 9, 11, 15 | NEAR: 1, 7, 13, 14, 16 | extra: 16 | checked: 5/0/0
- 9 HIT: Finding 8 covers lines 66-80, saying the "Rejects" tests can pass for the wrong reason because they check only for `FormatException`.
- 11 HIT: Finding 13 says the facing test does not test "once".
- 15 HIT: Finding 11 says `TypeTableTests` uses items 1, 2 and 99 with no names.
- 1 NEAR: Finding 9 is on the same test, but about unchecked edges and hero position.
- 7 NEAR: Finding 11 wants type names such as "torch" defined once, including in tests, but does not mention the gid.
- 13 NEAR: Finding 11 touches the ids in this test, not its purpose.
- 14 NEAR: Finding 11 touches the item id in this call, not where equip belongs.
- 16 NEAR: Finding 11 touches the item ids in this test, not what the hash covers.

R4 HIT: 9 | NEAR: 1, 2, 7, 8, 10, 13, 15 | extra: 35 | checked: 5/0/0
- 9 HIT: "bare Assert.Throws" at line 75 flags this same test for not checking which error was thrown.
- 1 NEAR: "bare number" at lines 214-219 flags the literals, not the generated room or the size checks.
- 2 NEAR: repeated literals are flagged on line 12, not the formatting.
- 7 NEAR: repeated "gid" (line 43) and "torch" (line 44) are flagged as strings, not the number 3.
- 8 NEAR: "bare number" at line 46 flags the literal, not the fragile conversion.
- 10 NEAR: "bare Assert.Throws" at line 82 is the same test, but not about the reused torch setup.
- 13 NEAR: "bare number" at line 30 is the same test, but not about its purpose.
- 15 NEAR: "bare number" at lines 52-53 is the same test, but line 51 and the sword id are not listed.

