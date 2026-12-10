# Graph Report - Burmalda  (2026-12-05)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 4809 nodes · 16054 edges · 193 communities (152 shown, 41 thin omitted)
- Extraction: 72% EXTRACTED · 28% INFERRED · 0% AMBIGUOUS · INFERRED: 4538 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `73d7479a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Community 0
- Community 1
- Community 2
- Community 3
- Community 4
- Community 5
- Community 6
- Community 7
- Community 8
- Community 9
- Community 10
- Community 11
- Community 12
- Community 13
- Community 14
- Community 15
- Community 16
- Community 17
- Community 18
- Community 19
- Community 20
- Community 21
- Community 22
- Community 23
- Community 24
- Community 25
- Community 26
- Community 27
- Community 28
- Community 29
- Community 30
- Community 31
- Community 32
- Community 33
- Community 34
- Community 35
- Community 36
- Community 37
- Community 38
- Community 39
- Community 40
- Community 41
- Community 42
- Community 43
- Community 44
- Community 45
- Community 46
- Community 47
- Community 48
- Community 49
- Community 50
- Community 51
- Community 52
- Community 53
- Community 54
- Community 55
- Community 56
- Community 57
- Community 58
- Community 59
- Community 60
- Community 61
- Community 62
- Community 63
- Community 64
- Community 65
- Community 66
- Community 67
- Community 68
- Community 69
- Community 70
- Community 71
- Community 72
- Community 73
- Community 74
- Community 75
- Community 76
- Community 77
- Community 78
- Community 79
- Community 80
- Community 81
- Community 82
- Community 83
- Community 84
- Community 85
- Community 86
- Community 87
- Community 88
- Community 89
- Community 90
- Community 91
- Community 92
- Community 93
- Community 94
- Community 95
- Community 96
- Community 97
- Community 98
- Community 99
- Community 100
- Community 101
- Community 102
- Community 103
- Community 104
- Community 105
- Community 106
- Community 107
- Community 108
- Community 109
- Community 110
- Community 111
- Community 112
- Community 113
- Community 114
- Community 115
- Community 116
- Community 117
- Community 118
- Community 119
- Community 120
- Community 121
- Community 122
- Community 124
- Community 125
- Community 126
- Community 127
- Community 128
- Community 129
- Community 130
- Community 131
- Community 132
- Community 133
- Community 134
- Community 135
- Community 136
- Community 137
- Community 138
- Community 139
- Community 140
- Community 141
- Community 142
- Community 143
- Community 144
- Community 145
- Community 146
- Community 147
- Community 149
- Community 150
- Community 151
- Community 152
- Community 153
- Community 154
- Community 155
- Community 156
- Community 157
- Community 158
- Community 159
- Community 160
- Community 161
- Community 162
- Community 163
- Community 164
- Community 165
- Community 166
- Community 167
- Community 168
- Community 169
- Community 170
- Community 171
- Community 172
- Community 173
- Community 174
- Community 176
- Community 177
- Community 178
- Community 179
- Community 180
- Community 181
- Community 182
- Community 183
- Community 184
- Community 185
- Community 186
- Community 188
- Community 189
- Community 190
- Community 191
- Community 192

## God Nodes (most connected - your core abstractions)
1. `GridCoordinate` - 686 edges
2. `Tile` - 184 edges
3. `TunnelGrid` - 175 edges
4. `Burmalda.Core` - 141 edges
5. `SegmentTemplate` - 133 edges
6. `GridTraceTrail` - 128 edges
7. `TileVisualState` - 114 edges
8. `GridTraceInputController` - 114 edges
9. `Burmalda.Movement` - 99 edges
10. `PlaytestRun` - 97 edges

## Surprising Connections (you probably didn't know these)
- `Trigger` --calls--> `GridCoordinate`  [INFERRED]
  Assets/Scripts/Movement/Tests/MovingWallTrapTests.cs → Assets/Scripts/Core/GridCoordinate.cs
- `Tile` --references--> `GridCoordinate`  [EXTRACTED]
  Assets/Scripts/Core/Tile.cs → Assets/Scripts/Core/GridCoordinate.cs
- `Tile` --references--> `LethalTrapType`  [EXTRACTED]
  Assets/Scripts/Core/Tile.cs → Assets/Scripts/Core/LethalTrapType.cs
- `Tile` --references--> `MovingWallMode`  [EXTRACTED]
  Assets/Scripts/Core/Tile.cs → Assets/Scripts/Core/MovingWallMode.cs
- `Tile` --references--> `RowWaveDirection`  [EXTRACTED]
  Assets/Scripts/Core/Tile.cs → Assets/Scripts/Core/RowWaveDirection.cs

## Import Cycles
- None detected.

## Communities (193 total, 41 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.03
Nodes (40): TileTests, Tile, ArrowWaveDirection, ArrowWaveTargetRow, BladeTactTargetRow, Coordinate, CurrentWriteSource, DecayElapsedSeconds (+32 more)

### Community 1 - "Community 1"
Cohesion: 0.04
Nodes (15): MultiplierCurve, Burmalda.RunModifiers.Tests, Burmalda.Altar.Tests, Burmalda.Sanctuary.Tests, Burmalda.FateRoll.Tests, Burmalda.Playtest.Tests, Burmalda.Core, Burmalda.Progression.Tests (+7 more)

### Community 2 - "Community 2"
Cohesion: 0.05
Nodes (10): ExtraTrapDensity, BotEvacuationModel, Burmalda.Artifacts, Burmalda.Camp, Burmalda.Altar, Burmalda.Playtest, Burmalda.Achievements, Burmalda.Persistence (+2 more)

### Community 3 - "Community 3"
Cohesion: 0.05
Nodes (21): CleanPassStreakSystem, Glow, Streak, CurrencyController, Coins, RunManaCrystals, Streak, IdolChargeSystem (+13 more)

### Community 4 - "Community 4"
Cohesion: 0.04
Nodes (92): dependencies, com.gamelovers.mcp-unity@https://github.com/CoderGamester/mcp-..., com.unity.ai.navigation@2.0.14, com.unity.collab-proxy@2.13.5, com.unity.ide.rider@3.0.38, com.unity.ide.visualstudio@2.0.26, com.unity.inputsystem@1.20.0, com.unity.modules.accessibility@1.0.0 (+84 more)

### Community 5 - "Community 5"
Cohesion: 0.06
Nodes (7): RelicCatalogTests, MultiplierCurveTests, NoKeysTests, DecayPulseControllerTests, RelicIconPainterTests, TrapRevealFeedbackTests, RunStateTests

### Community 6 - "Community 6"
Cohesion: 0.08
Nodes (22): TileDebugColorTests, TileVisualState, DecayProgress01, HasSarcophagus, IsAltar, IsBlocked, IsBombCollapsed, IsBombWarningActive (+14 more)

### Community 7 - "Community 7"
Cohesion: 0.09
Nodes (4): EconomyDebugPanel, FateRollOverlay, RunHudTogglePanel, TrapDensityDebugPanel

### Community 8 - "Community 8"
Cohesion: 0.08
Nodes (11): DebugPanelLayout, DecayCollapseFeedback, BurmaldaHudPalette, TrapRevealFeedback, TrapInsight, HasTrapContentsInsight, HasTrapTypeInsight, Burmalda.DebugVisuals (+3 more)

### Community 9 - "Community 9"
Cohesion: 0.10
Nodes (4): GridTraceTrail, CurrentPosition, Path, GridTraceTrailTests

### Community 10 - "Community 10"
Cohesion: 0.10
Nodes (10): SegmentReachabilityValidator, SegmentTemplate, DifficultyTier, Family, Name, RewardTag, RowCount, Width (+2 more)

### Community 11 - "Community 11"
Cohesion: 0.06
Nodes (18): CampController, Camp, Carried, Coins, Evacuation, EvacuationSystem, CanEvacuate, HasEvacuated (+10 more)

### Community 12 - "Community 12"
Cohesion: 0.07
Nodes (23): AltarController, ActiveAfisha, ActiveSession, Build, Collection, Context, ContextProxy, CurrentYarus (+15 more)

### Community 13 - "Community 13"
Cohesion: 0.11
Nodes (11): RunSeed, Value, SegmentSelectionContext, AllowTraining, Easy, NoRelief, SectionProgress, Yarus (+3 more)

### Community 14 - "Community 14"
Cohesion: 0.14
Nodes (10): TunnelCameraFollowTests, TunnelCameraFollow, CurrentPosition, CurrentRotation, HeightOffset, IntroHeightOffsetZ, IntroPitchDegrees, PitchDegrees (+2 more)

### Community 15 - "Community 15"
Cohesion: 0.05
Nodes (6): CameraAnchorDebugPanel, DeathNotificationOverlay, IsShowingDeathNotification, FrameRateSetup, RestartButton, ReturnToCampDebugButton

### Community 16 - "Community 16"
Cohesion: 0.12
Nodes (3): CampArtPainter, RelicIconPainter, TileDebugColor

### Community 17 - "Community 17"
Cohesion: 0.10
Nodes (7): SaveController, SaveCoordinator, IsBlocked, IsLoaded, LoadStatus, SaveCoordinatorTests, Parts

### Community 18 - "Community 18"
Cohesion: 0.11
Nodes (3): TemplateRouteMetrics, YarusGenerationTests, YarusTemplateRules

### Community 19 - "Community 19"
Cohesion: 0.10
Nodes (14): CollectionProgress, ActiveIdolId, ActiveTotemId, FirstPartGranted, Levels, Parts, CollectionProgressLoadoutTests, Level (+6 more)

### Community 20 - "Community 20"
Cohesion: 0.20
Nodes (4): SegmentRowProvider, CurrentYarus, YarusProgress, SegmentRowProviderTests

### Community 21 - "Community 21"
Cohesion: 0.06
Nodes (26): SegmentTemplateCatalog, All, SegmentTileType, Altar, ArrowWaveTrigger, BladeTactTrigger, Blocked, BombTrigger (+18 more)

### Community 22 - "Community 22"
Cohesion: 0.13
Nodes (13): AltarOffer, ContainsProtectiveAmulet, Options, ThirdFromTalisman, AltarPickSession, Offer, Options, Pending (+5 more)

### Community 23 - "Community 23"
Cohesion: 0.05
Nodes (38): PlaytestDebug, HazardRecord, PlaytestRun, ActiveIdolId, ActiveSanctuary, ActiveSession, Build, CanEvacuate (+30 more)

### Community 24 - "Community 24"
Cohesion: 0.07
Nodes (29): GodRank, Junior, Middle, Senior, GodTable, All, YarusGod, God (+21 more)

### Community 26 - "Community 26"
Cohesion: 0.11
Nodes (16): Camp, PendingPartChoice, Progress, UnopenedSarcophagi, SarcophagusContents, Coins, Loot, Rarity (+8 more)

### Community 27 - "Community 27"
Cohesion: 0.16
Nodes (12): AchievementDefinition, ConditionMet, Id, Name, UnlockArtifactId, AchievementTracker, GrantedIds, AchievementDefinitionTests (+4 more)

### Community 28 - "Community 28"
Cohesion: 0.09
Nodes (12): IdolAbilityContext, Effects, Grid, Now, Trail, IdolRunSystem, IsTargeting, TargetingIdolId (+4 more)

### Community 29 - "Community 29"
Cohesion: 0.10
Nodes (18): RelicEffectState, BearTrapEscapeMultiplier, CollapseHeld, CollapseSpeedMultiplier, DecayRateMultiplier, IsMorokActive, IsNightActive, ManaMultiplier (+10 more)

### Community 30 - "Community 30"
Cohesion: 0.19
Nodes (8): TunnelObstacleGeneratorTests, TunnelObstacleGenerator, ArrowWaveThreshold, BladeTactThreshold, BlockedThreshold, BombThreshold, FallingRockThreshold, LavaThreshold

### Community 31 - "Community 31"
Cohesion: 0.15
Nodes (3): TunnelDebugVisual, FloorSurfaceHeight, IsEnabled

### Community 32 - "Community 32"
Cohesion: 0.20
Nodes (7): Sarcophagus, God, Rank, Rarity, SarcophagusLootRoller, SarcophagusRarityRoller, SarcophagusLootTests

### Community 33 - "Community 33"
Cohesion: 0.17
Nodes (6): HudUiPrimitives, CurrencyCounter, CurrencyIconShape, Circle, Diamond, SharedFont

### Community 34 - "Community 34"
Cohesion: 0.11
Nodes (7): IYandexBridge, FakeYandexBridge, YandexPlatformServicesTests, YandexPlatformServices, IsInitialized, Language, Burmalda.Platform.Tests

### Community 35 - "Community 35"
Cohesion: 0.06
Nodes (37): dependencies, depth, source, version, dependencies, depth, source, version (+29 more)

### Community 36 - "Community 36"
Cohesion: 0.08
Nodes (19): ReplaceCandidates, ArtifactCategory, Amulet, Rune, Talisman, RelicCatalog, All, RelicDefinition (+11 more)

### Community 37 - "Community 37"
Cohesion: 0.06
Nodes (36): dependencies, depth, source, url, version, dependencies, depth, source (+28 more)

### Community 38 - "Community 38"
Cohesion: 0.07
Nodes (35): dependencies, depth, source, version, dependencies, depth, source, version (+27 more)

### Community 39 - "Community 39"
Cohesion: 0.13
Nodes (4): AltarPickFlowTests, GridCoordinate, Column, Row

### Community 40 - "Community 40"
Cohesion: 0.13
Nodes (4): TotemEffectsTests, TotemRevealSystem, TotemController, Effects

### Community 41 - "Community 41"
Cohesion: 0.08
Nodes (17): AltarContextAdapter, CurrentYarus, RunSeed, RunBootstrap, Altar, Camp, Currency, Decay (+9 more)

### Community 42 - "Community 42"
Cohesion: 0.09
Nodes (7): TrailDecayController, Decay, CoreLoopIntegrationTests, RunController, LastDeathReason, RollDieOverride, RunState

### Community 43 - "Community 43"
Cohesion: 0.13
Nodes (3): GridCoordinateTests, TrailDecaySystemTests, RunEffectsTrapTests

### Community 44 - "Community 44"
Cohesion: 0.18
Nodes (6): RowWaveDirection, LeftToRight, RightToLeft, ArrowWaveTrapSystem, ActiveWave, ArrowWaveTrapSystemTests

### Community 45 - "Community 45"
Cohesion: 0.07
Nodes (28): IRunEffects, BearTrapEscapeMultiplier, CollapseHeld, CollapseSpeedMultiplier, DecayRateMultiplier, ManaMultiplier, ResonanceBonus, SourceManaMultiplier (+20 more)

### Community 46 - "Community 46"
Cohesion: 0.13
Nodes (10): GridTraceInputControllerDecayIntegrationTests, RunEffectsDecayTests, TrailDecaySystem, CarriedSarcophagi, CarriedSarcophagusFactor, IsCurrentTileDestroyed, IsSuspended, NextTileLifetimeSeconds (+2 more)

### Community 47 - "Community 47"
Cohesion: 0.13
Nodes (19): add_block(), create_floor_modules(), create_prism(), create_textures(), base_color(), normal(), create_wall_modules(), export_assets() (+11 more)

### Community 48 - "Community 48"
Cohesion: 0.06
Nodes (32): dependencies, depth, source, url, version, dependencies, depth, source (+24 more)

### Community 49 - "Community 49"
Cohesion: 0.08
Nodes (25): CollectibleCatalog, All, CollectibleItem, Id, Kind, Name, PartsRequired, Rarity (+17 more)

### Community 50 - "Community 50"
Cohesion: 0.08
Nodes (7): RunHudDataSources, ActiveSanctuary, LastReturnResult, Burmalda.Progression, Burmalda.Currencies, Burmalda.Camp.Tests, Burmalda.Persistence.Tests

### Community 51 - "Community 51"
Cohesion: 0.18
Nodes (4): FallingRockTrapSystem, FallingRockTrapSystemTests, TrapSystemsController, CurrentTierProvider

### Community 53 - "Community 53"
Cohesion: 0.15
Nodes (7): CollectibleKind, Idol, Totem, CampScreen, Camp, Column, CampArtPainterTests

### Community 54 - "Community 54"
Cohesion: 0.09
Nodes (6): FrameRateOverlay, HudCounterAnimator, HudPulseAnimation, HudWorldPulseAnimation, RunHudDesignOverlay, TierTopOffset

### Community 55 - "Community 55"
Cohesion: 0.07
Nodes (29): depth, source, version, dependencies, depth, source, version, dependencies (+21 more)

### Community 56 - "Community 56"
Cohesion: 0.12
Nodes (10): AltarOfferRequest, AfishaThreats, Build, IsLastAltarBeforeShrine, IsOpened, ProtectiveAmuletAlreadyOffered, Seed, ShrineYarus (+2 more)

### Community 57 - "Community 57"
Cohesion: 0.08
Nodes (18): IdolEffects, BearTrapEscapeMultiplier, CollapseHeld, CollapseSpeedMultiplier, DecayRateMultiplier, IsFreezeActive, IsInvulnerable, IsSlowActive (+10 more)

### Community 58 - "Community 58"
Cohesion: 0.11
Nodes (7): Burmalda.Sanctuary, Burmalda.Bootstrap.Tests, Burmalda.RunLifecycle, Burmalda.RunLifecycle.Tests, Burmalda.Decay, Burmalda.FateRoll, Burmalda.IntegrationTests

### Community 59 - "Community 59"
Cohesion: 0.15
Nodes (5): TunnelGridTests, TunnelGrid, MaterializedTiles, Width, TilePreviewHighlighterTests

### Community 60 - "Community 60"
Cohesion: 0.16
Nodes (5): RunBootstrapTests, SegmentGenerationController, CurrentYarus, RunSeedValue, YarusProgress

### Community 61 - "Community 61"
Cohesion: 0.15
Nodes (9): RewardTrapConflictValidator, Conflict, RewardColumn, RewardRow, RewardType, TriggerColumn, TriggerRow, TriggerType (+1 more)

### Community 62 - "Community 62"
Cohesion: 0.17
Nodes (4): SegmentGenerationCoexistenceTests, TunnelGridRevealTests, TunnelGridReveal, TunnelObstacleController

### Community 63 - "Community 63"
Cohesion: 0.25
Nodes (3): GridTraceInputControllerTapTests, TileVisualMarker, Coordinate

### Community 64 - "Community 64"
Cohesion: 0.13
Nodes (11): FakeContext, CurrentYarus, RunSeed, AltarContextAdapterTests, Absorb, ThreatType, Blunt, Explosion (+3 more)

### Community 65 - "Community 65"
Cohesion: 0.12
Nodes (11): LethalTrapType, ArrowWave, BladeTact, BombBlast, Lava, MovingWallCrush, RunState, FateModifier (+3 more)

### Community 66 - "Community 66"
Cohesion: 0.12
Nodes (14): RunModifiers, ActiveOmen, AltarsBeforeBossCount, BonusFreeRerollsPerAltar, BossRequiredEnergyMultiplier, CoinsOnReturnMultiplier, DecayThresholdMultiplier, ManaCrystalRewardMultiplier (+6 more)

### Community 67 - "Community 67"
Cohesion: 0.15
Nodes (7): SanctuaryRiftSubtype, Resonance, Vein, SanctuaryMultiplier, CurrentMultiplier, RunEffectsSanctuaryTests, RoomMultiplierTests

### Community 68 - "Community 68"
Cohesion: 0.25
Nodes (5): MovingWallTrap, ActiveClosure, MovingWallTrapTests, TargetRow, Trigger

### Community 69 - "Community 69"
Cohesion: 0.13
Nodes (4): TunnelCameraDepthVisibilityTests, TunnelCameraFramingTests, TunnelCameraAnchor, TunnelCameraFraming

### Community 70 - "Community 70"
Cohesion: 0.08
Nodes (24): UNITY_EMAIL, UNITY_LICENSE, UNITY_LICENSE_B64, UNITY_PASSWORD, jobs, test, name, on (+16 more)

### Community 71 - "Community 71"
Cohesion: 0.10
Nodes (3): ProductIdentitySetup, WebGLBuild, Burmalda.EditorTools

### Community 72 - "Community 72"
Cohesion: 0.14
Nodes (22): IdolAbilities, BreachAbility, IdolId, Targeting, PassageAbility, IdolId, Targeting, RushAbility (+14 more)

### Community 75 - "Community 75"
Cohesion: 0.30
Nodes (3): BladeTactTrapSystem, ActiveBladeTact, BladeTactTrapSystemTests

### Community 76 - "Community 76"
Cohesion: 0.20
Nodes (5): TunnelCameraViewportFramingTests, WorldGridProjectionTests, WorldGridProjection, TileSize, Width

### Community 77 - "Community 77"
Cohesion: 0.15
Nodes (6): ISaveStorage, LocalSaveStorage, SaveStorageFactory, SaveStorageFactoryTests, YandexCloudSaveStorage, Current

### Community 78 - "Community 78"
Cohesion: 0.08
Nodes (23): if, permissions, runs-on, steps, types, types, jobs, claude (+15 more)

### Community 79 - "Community 79"
Cohesion: 0.08
Nodes (24): dependencies, depth, source, url, version, dependencies, depth, source (+16 more)

### Community 80 - "Community 80"
Cohesion: 0.14
Nodes (3): RuneActions, RuneActionsTests, TrapPrior

### Community 82 - "Community 82"
Cohesion: 0.13
Nodes (17): TotemEffects, ActiveId, BearTrapEscapeMultiplier, CollapseHeld, CollapseSpeedMultiplier, DecayRateMultiplier, FateBonus, MaangMaxGroup (+9 more)

### Community 83 - "Community 83"
Cohesion: 0.13
Nodes (8): SanctuaryTileKind, Echo, Resonance, Rift, Vein, TilePreviewController, TilePreviewHighlighter, IsEnabled

### Community 84 - "Community 84"
Cohesion: 0.24
Nodes (4): TrailMultiplierSystemTests, TrailMultiplierSystem, CurrentMultiplier, TurnCount

### Community 85 - "Community 85"
Cohesion: 0.11
Nodes (15): GridTraceInputController, AlternativeMove, CurrentScreenPosition, ExamineTarget, Grid, IsAlive, IsInputLocked, IsPressed (+7 more)

### Community 86 - "Community 86"
Cohesion: 0.32
Nodes (3): SaveData, ProgressSnapshotTests, Fixture

### Community 87 - "Community 87"
Cohesion: 0.18
Nodes (9): BotPolicyConfig, BotPolicyKind, Cautious, Greedy, Skilled, PlaytestCareer, RunSummary, Coins (+1 more)

### Community 88 - "Community 88"
Cohesion: 0.13
Nodes (6): SanctuaryController, ActiveSanctuary, DepthRecord, DepthTier, SanctuaryRunSystem, ActiveSanctuary

### Community 89 - "Community 89"
Cohesion: 0.13
Nodes (10): TombEnvironmentIntegrationSetup, TombEnvironmentCatalog, FloorCracked, FloorIntact, FloorWorn, SharedMaterial, WallCorner, WallStraight (+2 more)

### Community 90 - "Community 90"
Cohesion: 0.09
Nodes (15): ConfigurableRunEffects, BearTrapEscapeMultiplier, CollapseHeld, CollapseSpeedMultiplier, DecayRateMultiplier, ManaMultiplier, ResonanceBonus, SourceManaMultiplier (+7 more)

### Community 93 - "Community 93"
Cohesion: 0.15
Nodes (9): FateRollOutcomeText, FateRollOutcomeTextTests, FateRollResult, Die1, Die2, Modifier, Outcome, RollIndex (+1 more)

### Community 94 - "Community 94"
Cohesion: 0.09
Nodes (21): TileArtKind, AboutToDecay, Altar, Blocked, BombHole, BombWarning, CurrentPosition, Destroyed (+13 more)

### Community 95 - "Community 95"
Cohesion: 0.13
Nodes (7): IPlatformServices, IsInitialized, Language, NullPlatformServices, IsInitialized, Language, NullPlatformServicesTests

### Community 96 - "Community 96"
Cohesion: 0.13
Nodes (13): OmenCardText, Card, Complication, Name, Reward, OmenCardTextTests, OmenId, BlindDescent (+5 more)

### Community 97 - "Community 97"
Cohesion: 0.20
Nodes (4): SaveEnvelope, SaveFormat, SaveReadResult, SaveFormatTests

### Community 98 - "Community 98"
Cohesion: 0.10
Nodes (21): dependencies, depth, source, version, dependencies, depth, source, version (+13 more)

### Community 99 - "Community 99"
Cohesion: 0.10
Nodes (19): name, runs-on, steps, BASE_REF, LABELS, jobs, check, name (+11 more)

### Community 100 - "Community 100"
Cohesion: 0.10
Nodes (20): dependencies, depth, hash, source, version, dependencies, depth, source (+12 more)

### Community 104 - "Community 104"
Cohesion: 0.34
Nodes (3): CompositeSaveStorage, CompositeSaveStorageTests, FakeSaveStorage

### Community 105 - "Community 105"
Cohesion: 0.15
Nodes (6): ReadmeEditor, BodyStyle, ButtonStyle, HeadingStyle, LinkStyle, TitleStyle

### Community 106 - "Community 106"
Cohesion: 0.12
Nodes (4): TileGuardStrictModeSetUp, TileGuardStrictModeSetUp, TileGuardStrictModeSetUp, Burmalda.Core.Tests

### Community 107 - "Community 107"
Cohesion: 0.19
Nodes (3): ProceduralSfx, DecayPulseController, TrapRevealController

### Community 110 - "Community 110"
Cohesion: 0.19
Nodes (5): TrapEncounterStatsTests, TrapEncounterStats, RowsTraversed, TrapsTriggered, TrapEncounterTracker

### Community 111 - "Community 111"
Cohesion: 0.24
Nodes (3): LeverActivationController, LeverActivationSystem, LeverActivationSystemTests

### Community 112 - "Community 112"
Cohesion: 0.18
Nodes (5): FateOutcome, Death, InPlace, ToAltar, FateRollRulesTests

### Community 113 - "Community 113"
Cohesion: 0.30
Nodes (6): RealTimeThreatScheduler, PendingActivation, Coordinate, SecondsRemaining, PendingCount, RealTimeThreatSchedulerTests

### Community 114 - "Community 114"
Cohesion: 0.21
Nodes (5): FateChances, AltarPercent, DeathPercent, InPlacePercent, FateRollRules

### Community 115 - "Community 115"
Cohesion: 0.21
Nodes (13): CompositeRunEffects, BearTrapEscapeMultiplier, CollapseHeld, CollapseSpeedMultiplier, DecayRateMultiplier, ManaMultiplier, ResonanceBonus, SourceManaMultiplier (+5 more)

### Community 117 - "Community 117"
Cohesion: 0.22
Nodes (4): ArrowProjectileVisual, ActiveProjectile, IsEnabled, ArrowProjectileVisualController

### Community 118 - "Community 118"
Cohesion: 0.26
Nodes (5): FrameRateMonitor, LastFrameTimeSeconds, SmoothedFps, SmoothedFrameTimeSeconds, FrameRateMonitorTests

### Community 119 - "Community 119"
Cohesion: 0.12
Nodes (16): RelicGlyph, Blades, Block, Bolt, Burst, Cross, Diamond, Dots (+8 more)

### Community 121 - "Community 121"
Cohesion: 0.28
Nodes (5): PlatformPauseController, FakePlatformServices, IsInitialized, Language, PlatformPauseControllerTests

### Community 122 - "Community 122"
Cohesion: 0.12
Nodes (16): dependencies, depth, source, version, dependencies, depth, source, version (+8 more)

### Community 124 - "Community 124"
Cohesion: 0.24
Nodes (4): IdolRunSystemTests, FakeAbility, IdolId, Targeting

### Community 125 - "Community 125"
Cohesion: 0.15
Nodes (11): TrapGroups, TrapKind, Arrows, BearTrap, Blades, Bomb, Boulder, Crusher (+3 more)

### Community 126 - "Community 126"
Cohesion: 0.36
Nodes (3): PersistentWallet, Balance, PersistentWalletTests

### Community 128 - "Community 128"
Cohesion: 0.24
Nodes (3): IdolHudOverlay, RuneHudOverlay, Slot

### Community 129 - "Community 129"
Cohesion: 0.23
Nodes (3): TileArtCatalogTests, TileArtCatalog, CrackMaskTexture

### Community 130 - "Community 130"
Cohesion: 0.16
Nodes (3): PlatformServicesFactory, PlatformServicesFactoryTests, Burmalda.Platform

### Community 131 - "Community 131"
Cohesion: 0.25
Nodes (4): GameplayMarks, PlatformHost, Services, GameplayMarksTests

### Community 132 - "Community 132"
Cohesion: 0.44
Nodes (4): OmenPool, UnlockedIds, OmenSelectionSystem, OmenSelectionSystemTests

### Community 134 - "Community 134"
Cohesion: 0.13
Nodes (15): dependencies, depth, source, version, dependencies, depth, source, version (+7 more)

### Community 135 - "Community 135"
Cohesion: 0.13
Nodes (15): dependencies, depth, source, version, dependencies, depth, source, version (+7 more)

### Community 136 - "Community 136"
Cohesion: 0.13
Nodes (15): dependencies, depth, source, version, dependencies, depth, source, version (+7 more)

### Community 137 - "Community 137"
Cohesion: 0.18
Nodes (5): TunnelCameraController, AnchorViewportY, BackToleranceViewportFraction, SoftBoundaryStartFraction, ToleranceViewportFraction

### Community 139 - "Community 139"
Cohesion: 0.16
Nodes (7): CollapseState, BasePosition, BaseRotation, TiltTarget, FreshTileVariant, Rotation, TextureIndex

### Community 140 - "Community 140"
Cohesion: 0.14
Nodes (13): name, runs-on, steps, jobs, check, name, on, pull_request (+5 more)

### Community 141 - "Community 141"
Cohesion: 0.36
Nodes (4): CollapseFront, RowPosition, RowsPerSecond, CollapseFrontTests

### Community 142 - "Community 142"
Cohesion: 0.18
Nodes (10): Sanctuary, AccumulatedIncome, Collapse, EntryRow, ExitRow, HasExited, IsActive, IsSarcophagusTaken (+2 more)

### Community 143 - "Community 143"
Cohesion: 0.15
Nodes (13): dependencies, depth, source, version, dependencies, depth, source, url (+5 more)

### Community 145 - "Community 145"
Cohesion: 0.21
Nodes (4): YarusProgressionTests, YarusProgression, DifficultyBand, DifficultyBand

### Community 146 - "Community 146"
Cohesion: 0.20
Nodes (7): AltarOfferGenerator, PlaytestProfile, Camp, Coins, LastOpenYarus, Pool, Rng

### Community 147 - "Community 147"
Cohesion: 0.42
Nodes (3): ArtifactCollection, RecordedIds, ArtifactCollectionTests

### Community 150 - "Community 150"
Cohesion: 0.18
Nodes (11): dependencies, depth, source, url, version, dependencies, depth, source (+3 more)

### Community 154 - "Community 154"
Cohesion: 0.20
Nodes (9): HazardCause, Arrows, Blades, Bomb, Collapse, Decay, Lava, Rock (+1 more)

### Community 156 - "Community 156"
Cohesion: 0.18
Nodes (10): dependencies, depth, source, version, dependencies, depth, source, version (+2 more)

### Community 157 - "Community 157"
Cohesion: 0.31
Nodes (5): AltarPickEvent, OfferedIds, PickedId, ReplacedId, Yarus

### Community 158 - "Community 158"
Cohesion: 0.22
Nodes (8): PedestalState, Assembled, Item, Kind, Level, Lit, PityGlow, Total

### Community 160 - "Community 160"
Cohesion: 0.44
Nodes (3): DepthRecord, BestTier, DepthRecordTests

### Community 164 - "Community 164"
Cohesion: 0.46
Nodes (3): RunDepthTier, CurrentTier, RunDepthTierTests

### Community 167 - "Community 167"
Cohesion: 0.29
Nodes (6): SegmentFamily, MinedSnake, Minefield, PillarHall, Relief, SnakeDoor

### Community 168 - "Community 168"
Cohesion: 0.62
Nodes (6): bash_json(), check(), file_json(), test-hooks.sh script, tb(), tf()

### Community 169 - "Community 169"
Cohesion: 0.33
Nodes (6): SarcophagusOpeningPhase, ChoosingPart, Closed, Finished, Idle, Opened

### Community 171 - "Community 171"
Cohesion: 0.33
Nodes (5): RunHudToggles, ShowFrameRateOverlay, ShowRunHud, ShowSanctuaryPreview, ShowTileDebugOverlay

### Community 172 - "Community 172"
Cohesion: 0.33
Nodes (4): SegmentRewardTag, Artifact, Coins, Mana

### Community 173 - "Community 173"
Cohesion: 0.33
Nodes (3): CurrentPitchDegrees, IntroTweenProgress01, TargetRotation

### Community 174 - "Community 174"
Cohesion: 0.40
Nodes (4): MovingWallMode, Both, FromLeft, FromRight

### Community 177 - "Community 177"
Cohesion: 0.40
Nodes (5): SaveReadStatus, Corrupt, Empty, Ok, TooNew

### Community 178 - "Community 178"
Cohesion: 0.40
Nodes (5): RunOutcome, Died, Evacuated, Running, Stuck

### Community 179 - "Community 179"
Cohesion: 0.50
Nodes (4): AltarPickState, Choosing, ChoosingReplacement, Done

### Community 180 - "Community 180"
Cohesion: 0.50
Nodes (4): SarcophagusRank, Junior, Middle, Senior

### Community 181 - "Community 181"
Cohesion: 0.50
Nodes (4): Landmark, AltarOne, AltarTwo, Boss

### Community 183 - "Community 183"
Cohesion: 0.50
Nodes (3): MCP_UNITY_SETTINGS_PATH, node, mcp-unity

### Community 184 - "Community 184"
Cohesion: 0.83
Nodes (3): editor_open(), check.sh script, usage()

### Community 185 - "Community 185"
Cohesion: 0.50
Nodes (3): ROWS_X, ROWS_Y, device-smoke-test.sh script

### Community 186 - "Community 186"
Cohesion: 0.67
Nodes (3): RoleWriteSource, Authored, Generated

## Knowledge Gaps
- **678 isolated node(s):** `ArrowWaveDirection`, `ArrowWaveTargetRow`, `BladeTactTargetRow`, `Coordinate`, `CurrentWriteSource` (+673 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 1057 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **41 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `GridCoordinate` connect `Community 39` to `Community 0`, `Community 2`, `Community 3`, `Community 5`, `Community 133`, `Community 9`, `Community 138`, `Community 11`, `Community 12`, `Community 139`, `Community 13`, `Community 15`, `Community 14`, `Community 19`, `Community 20`, `Community 149`, `Community 23`, `Community 155`, `Community 28`, `Community 30`, `Community 31`, `Community 161`, `Community 40`, `Community 41`, `Community 42`, `Community 43`, `Community 44`, `Community 46`, `Community 175`, `Community 51`, `Community 52`, `Community 54`, `Community 57`, `Community 59`, `Community 60`, `Community 62`, `Community 63`, `Community 65`, `Community 68`, `Community 69`, `Community 75`, `Community 76`, `Community 80`, `Community 81`, `Community 82`, `Community 83`, `Community 84`, `Community 85`, `Community 88`, `Community 90`, `Community 92`, `Community 101`, `Community 107`, `Community 109`, `Community 110`, `Community 111`, `Community 113`, `Community 117`, `Community 120`, `Community 124`, `Community 125`?**
  _High betweenness centrality (0.153) - this node is a cross-community bridge._
- **Are the 528 inferred relationships involving `GridCoordinate` (e.g. with `AltarPickFlowTests.Afisha_AfterYarus10_IsNull()` and `AltarPickFlowTests.Afisha_IsShownEvenWhenNothingToPick()`) actually correct?**
  _`GridCoordinate` has 528 INFERRED edges - model-reasoned connections that need verification._
- **What connects `ArrowWaveDirection`, `ArrowWaveTargetRow`, `BladeTactTargetRow` to the rest of the system?**
  _678 weakly-connected nodes found - possible missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.03386372909016728 - nodes in this community are weakly interconnected._
- **Why does `GridTraceInputController` connect `Community 85` to `Community 128`, `Community 3`, `Community 131`, `Community 7`, `Community 8`, `Community 9`, `Community 138`, `Community 11`, `Community 12`, `Community 137`, `Community 15`, `Community 16`, `Community 149`, `Community 153`, `Community 27`, `Community 28`, `Community 161`, `Community 163`, `Community 36`, `Community 166`, `Community 39`, `Community 40`, `Community 41`, `Community 42`, `Community 46`, `Community 51`, `Community 54`, `Community 59`, `Community 60`, `Community 62`, `Community 63`, `Community 69`, `Community 73`, `Community 76`, `Community 83`, `Community 88`, `Community 93`, `Community 101`, `Community 107`, `Community 109`, `Community 110`, `Community 111`, `Community 116`, `Community 117`?**
  _High betweenness centrality (0.070) - this node is a cross-community bridge._
- **Are the 86 inferred relationships involving `Tile` (e.g. with `TileTests.AdvanceDecay_AfterDestroyed_DoesNotAccumulateFurther()` and `TileTests.AdvanceDecay_BelowThreshold_DoesNotDestroyTile()`) actually correct?**
  _`Tile` has 86 INFERRED edges - model-reasoned connections that need verification._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.0438749757328674 - nodes in this community are weakly interconnected._