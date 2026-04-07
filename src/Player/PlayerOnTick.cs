/*
Copyright (C) 2024 Dea Brcka

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.
This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.
You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Utils;

namespace SharpTimer
{
    public partial class SharpTimer
    {
        private string GetMoreHudPrimaryColor(PlayerTimerInfo playerTimer)
        {
            return string.IsNullOrWhiteSpace(playerTimer.MoreHudPrimaryColor)
                ? primaryHUDcolor
                : playerTimer.MoreHudPrimaryColor;
        }

        private string GetMoreHudSecondaryColor(PlayerTimerInfo playerTimer)
        {
            return string.IsNullOrWhiteSpace(playerTimer.MoreHudSecondaryColor)
                ? secondaryHUDcolor
                : playerTimer.MoreHudSecondaryColor;
        }

        private string GetMoreHudTertiaryColor(PlayerTimerInfo playerTimer)
        {
            return string.IsNullOrWhiteSpace(playerTimer.MoreHudTertiaryColor)
                ? tertiaryHUDcolor
                : playerTimer.MoreHudTertiaryColor;
        }

        public void PlayerOnTick()
        {
            try
            {
                foreach (CCSPlayerController player in connectedPlayers.Values)
                {
                    if (player == null || !player.IsValid) continue;

                    var playerSlot = player.Slot;

                    if ((CsTeam)player.TeamNum == CsTeam.Spectator)
                    {
                        SpectatorOnTick(player);
                        continue;
                    }

                    if (playerTimers[playerSlot].IsAddingStartZone || playerTimers[playerSlot].IsAddingEndZone || playerTimers[playerSlot].IsAddingBonusStartZone || playerTimers[playerSlot].IsAddingBonusEndZone)
                    {
                        OnTickZoneTool(player);
                        continue;
                    }

                    if (playerTimers.TryGetValue(playerSlot, out PlayerTimerInfo? playerTimer) && IsAllowedPlayer(player))
                    {
                        if (!IsAllowedPlayer(player))
                        {
                            InvalidateTimer(player);
                            playerTimer.TicksSinceLastCmd++;
                            continue;
                        }

                        bool isOnBhopBlock = playerTimer.IsOnBhopBlock;
                        bool isTimerRunning = playerTimer.IsTimerRunning;
                        bool isBonusTimerRunning = playerTimer.IsBonusTimerRunning;
                        bool isTimerBlocked = playerTimer.IsTimerBlocked;
                        int timerTicks = playerTimer.TimerTicks;
                        PlayerButtons? playerButtons = player.Buttons;
                        Vector playerSpeed = player.PlayerPawn!.Value!.AbsVelocity;

                        bool keyEnabled = !playerTimer.HideKeys && keysOverlayEnabled;
                        bool hudEnabled = !playerTimer.HideTimerHud && hudOverlayEnabled;

                        string formattedPlayerVel = Math.Round(use2DSpeed ? playerSpeed.Length2D()
                                                                            : playerSpeed.Length())
                                                                            .ToString("0000");
                        int playerVel = int.Parse(formattedPlayerVel);
                        
                        string secondaryHUDcolorDynamic = "LimeGreen";
                        int[] velocityThresholds = { 349, 699, 1049, 1399, 1749, 2099, 2449, 2799, 3149, 3499 };
                        string[] hudColors = { "LimeGreen", "Lime", "GreenYellow", "Yellow", "Gold", "Orange", "DarkOrange", "Tomato", "OrangeRed", "Red", "Crimson" };

                        for (int i = 0; i < velocityThresholds.Length; i++)
                        {
                            if (playerVel < velocityThresholds[i])
                            {
                                secondaryHUDcolorDynamic = hudColors[i];
                                break;
                            }
                        }

                        string playerVelColor = useDynamicColor ? secondaryHUDcolorDynamic : secondaryHUDcolor;
                        string formattedPlayerPre = Math.Round(ParseVector(playerTimer.PreSpeed ?? "0 0 0").Length2D()).ToString("000");
                        string playerTime = FormatTime(timerTicks);
                        string playerBonusTime = FormatTime(playerTimer.BonusTimerTicks);
                        bool showMoreHud = playerTimer.ShowMoreHud;
                        string moreHudPrimaryColor = GetMoreHudPrimaryColor(playerTimer);
                        string moreHudSecondaryColor = GetMoreHudSecondaryColor(playerTimer);
                        string moreHudTertiaryColor = GetMoreHudTertiaryColor(playerTimer);
                        string compactTimerLine = BuildCompactTimerTextPlain(
                            isBonusTimerRunning ? playerBonusTime : isTimerRunning ? playerTime : FormatTime(0),
                            GetCompactRunProgress(playerTimer),
                            formattedPlayerVel);
                        string timerLine = isBonusTimerRunning
                                            ? showMoreHud
                                                ? $" <font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Bonus #{playerTimer.BonusStage} Timer:</font> <font class='fontSize-l horizontal-center' color='{moreHudPrimaryColor}'>{playerBonusTime}</font> <br>"
                                                : string.Empty
                                            : isTimerRunning
                                                ? showMoreHud
                                                    ? $" <font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Timer: </font><font class='fontSize-l horizontal-center' color='{moreHudPrimaryColor}'>{playerTime}</font> <font color='gray' class='fontSize-s stratum-bold-italic'>({GetPlayerPlacement(player)})</font>{((playerTimer.CurrentMapStage != 0 && useStageTriggers == true) ? $" <font color='gray' class='fontSize-s stratum-bold-italic'> {playerTimer.CurrentMapStage}/{stageTriggerCount}</font>" : "")} <br>"
                                                    : string.Empty
                                                : playerTimer.IsReplaying
                                                    ? $" <font class='horizontal-center' color='red'>◉ REPLAY {FormatTime(playerReplays[playerSlot].CurrentPlaybackFrame)}</font> <br>"
                                                    : "";

                        string veloLine = $" {(playerTimer.IsTester ? playerTimer.TesterSmolGif : "")}<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Speed:</font> {(playerTimer.IsReplaying ? "<font class=''" : "<font class='fontSize-l horizontal-center'")} color='{playerVelColor}'>{formattedPlayerVel}</font> <font class='fontSize-s stratum-bold-italic' color='gray'>({formattedPlayerPre})</font>{(playerTimer.IsTester ? playerTimer.TesterSmolGif : "")} <br>";

                        string syncLine = $"<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Sync:</font> <font class='fontSize-l horizontal-center color='{moreHudSecondaryColor}'>{playerTimer.Sync}%</font> <br>";

                        string infoLine = "";
                        if (playerTimer.CurrentZoneInfo.InBonusStartZone)
                        {
                            infoLine = GetBonusInfoLine(playerTimer);
                        }
                        else
                        {
                            infoLine = GetMainMapInfoLine(playerTimer);
                        }

                        string keysLineNoHtml = $"{(hudEnabled ? "<br>" : "")}<font class='fontSize-ml stratum-light-mono' color='{moreHudTertiaryColor}'>{((playerButtons & PlayerButtons.Moveleft) != 0 ? "A" : "_")} " +
                                                $"{((playerButtons & PlayerButtons.Forward) != 0 ? "W" : "_")} " +
                                                $"{((playerButtons & PlayerButtons.Moveright) != 0 ? "D" : "_")} " +
                                                $"{((playerButtons & PlayerButtons.Back) != 0 ? "S" : "_")} " +
                                                $"{((playerButtons & PlayerButtons.Jump) != 0 ? "J" : "_")} " +
                                                $"{((playerButtons & PlayerButtons.Duck) != 0 ? "C" : "_")}";

                        if (!startzoneJumping && playerTimers[player.Slot].inStartzone)
                        {
                            if((playerButtons & PlayerButtons.Jump) != 0)
                            {
                                player!.Pawn.Value!.AbsVelocity.Z = 0f;
                            }
                        }

                        string trackedTimesHud = GetTrackedTimesHud(player);
                        string hudContent = (hudEnabled ? timerLine +
                                            (showMoreHud && VelocityHudEnabled ? veloLine : "") +
                                            (showMoreHud && StrafeHudEnabled && !playerTimer.IsReplaying ? syncLine : "") +
                                            (showMoreHud ? infoLine : "") : "") +
                                            (keyEnabled && !playerTimer.IsReplaying ? keysLineNoHtml : "") +
                                            ((playerTimer.IsTester && !playerTimer.IsReplaying) ? $"{(!keyEnabled ? "<br>" : "")}" + playerTimer.TesterBigGif : "") +
                                            ((playerTimer.IsVip && !playerTimer.IsTester && !playerTimer.IsReplaying) ? $"{(!keyEnabled ? "<br><br>" : "")}" + $"<br><img src='https://files.catbox.moe/{playerTimer.VipBigGif}.gif'><br>" : "") +
                                            ((playerTimer.IsReplaying && playerTimer.VipReplayGif != "x") ? playerTimer.VipReplayGif : "") +
                                            trackedTimesHud;

                        if (hudEnabled && !showMoreHud)
                        {
                            player.PrintToCenter(compactTimerLine);
                        }
                        else if (!string.IsNullOrEmpty(hudContent))
                        {
                            player.PrintToCenterHtml(hudContent);
                        }

                        if (isTimerRunning)
                        {
                            playerTimer.TimerTicks++;
                            if (useStageTriggers) playerTimer.StageTicks++;
                        }
                        else if (isBonusTimerRunning)
                        {
                            playerTimer.BonusTimerTicks++;
                        }

                        if(playerTimer.currentStyle.Equals(4)) //check if 400vel
                        {
                            SetVelocity(player, player!.Pawn.Value!.AbsVelocity, 400);
                        }

                        if(playerTimer.currentStyle.Equals(10) && !player.PlayerPawn.Value.GroundEntity.IsValid) //check if ff
                        {
                            AddTimer(2.0f, () => { IncreaseVelocity(player); });
                        }

                        if (isOnBhopBlock)
                        {
                            playerTimer.TicksOnBhopBlock++;
                            if (playerTimer.TicksOnBhopBlock > bhopBlockTime)
                            {
                                RespawnPlayer(player);
                            }
                        }

                        if (useTriggers == false && isTimerBlocked == false)
                        {
                            CheckPlayerCoords(player, playerSpeed);
                        }
                        if (useTriggers == true && isTimerBlocked == false && useTriggersAndFakeZones == true)
                        {
                            CheckPlayerCoords(player, playerSpeed);
                        }

                        var playerEyeAngles = GetPawnEyeAngles(player.PlayerPawn?.Value);
                        if (jumpStatsEnabled == true) OnJumpStatTick(player, playerSpeed, player.Pawn?.Value!.CBodyComponent?.SceneNode!.AbsOrigin!, playerEyeAngles, playerButtons);
                        if (StrafeHudEnabled == true) OnSyncTick(player, playerButtons, playerEyeAngles);
                        

                        if (forcePlayerSpeedEnabled == true)
                        {
                            string designerName = player.Pawn!.Value!.WeaponServices!.ActiveWeapon?.Value?.DesignerName ?? "no_knife";
                            ForcePlayerSpeed(player, designerName);
                        }

                        if (playerTimer.IsRankPbCached == false)
                        {
                            var playerName = player.PlayerName;
                            var steamID = player.SteamID.ToString();
                            SharpTimerDebug($"{playerName} has rank and pb null... calling handler");
                            _ = Task.Run(async () => await RankCommandHandler(player, steamID, playerSlot, playerName, true, playerTimer.currentStyle));

                            playerTimer.IsRankPbCached = true;
                        }

                        //attempted bugfix on rank not appearing
                        if (playerTimer.CachedMapPlacement == null && !playerTimer.IsRankPbReallyCached)
                        {
                            var playerName = player.PlayerName;
                            var steamID = player.SteamID.ToString();
                            SharpTimerDebug($"{playerName} CachedMapPlacement is still null, calling rank handler once more");
                            AddTimer(3.0f, () => { _ = Task.Run(async () => await RankCommandHandler(player, steamID, playerSlot, playerName, true, playerTimer.currentStyle)); });                           
                            playerTimer.IsRankPbReallyCached = true;
                        }

                        if (playerTimer.changedStyle)
                        {
                            var playerName = player.PlayerName;
                            var steamID = player.SteamID.ToString();
                            _ = Task.Run(async () => await RankCommandHandler(player, steamID, playerSlot, playerName, true, playerTimer.currentStyle));                           
                            playerTimer.changedStyle = false;
                        }

                        if (displayScoreboardTags == true)
                        {
                            if (playerTimer.TicksSinceLastRankUpdate > 511 &&
                            playerTimer.CachedRank != null &&
                            (player.Clan != null || !player.Clan!.Contains($"[{playerTimer.CachedRank}]")))
                            {
                                AddScoreboardTagToPlayer(player, playerTimer.CachedRank);
                                playerTimer.TicksSinceLastRankUpdate = 0;
                                SharpTimerDebug($"Setting Scoreboard Tag for {player.PlayerName} from TimerOnTick");
                            }
                        }

                        if (playerTimer.IsSpecTargetCached == false || specTargets.ContainsKey(player.Pawn!.Value!.EntityHandle.Index) == false)
                        {
                            specTargets[player.Pawn!.Value!.EntityHandle.Index] = new CCSPlayerController(player.Handle);
                            playerTimer.IsSpecTargetCached = true;
                            SharpTimerDebug($"{player.PlayerName} was not in specTargets, adding...");
                        }

                        if (removeCollisionEnabled == true)
                        {
                            if (player.PlayerPawn!.Value.Collision.CollisionGroup != (byte)CollisionGroup.COLLISION_GROUP_DISSOLVING || player.PlayerPawn.Value.Collision.CollisionAttribute.CollisionGroup != (byte)CollisionGroup.COLLISION_GROUP_DISSOLVING)
                            {
                                SharpTimerDebug($"{player.PlayerName} has wrong collision group... RemovePlayerCollision");
                                RemovePlayerCollision(player);
                            }
                        }

                        if (removeCrouchFatigueEnabled == true)
                        {
                            if (playerTimer.MovementService != null && playerTimer.MovementService.DuckSpeed != 7.0f)
                            {
                                playerTimer.MovementService.DuckSpeed = 7.0f;
                            }
                        }

                        if (((PlayerFlags)player.Pawn.Value.Flags & PlayerFlags.FL_ONGROUND) != PlayerFlags.FL_ONGROUND)
                        {
                            playerTimer.TicksInAir++;
                            if (playerTimer.TicksInAir == 1)
                            {
                                playerTimer.PreSpeed = $"{playerSpeed.X} {playerSpeed.Y} {playerSpeed.Z}";
                            }
                        }
                        else
                        {
                            playerTimer.TicksInAir = 0;
                        }

                        if (enableReplays)
                        {
                            if (!playerTimer.IsReplaying && (timerTicks > 0 || playerTimer.BonusTimerTicks > 0) && playerTimer.IsRecordingReplay && !isTimerBlocked)
                            {
                                ReplayUpdate(player, timerTicks);
                            }

                            if (playerTimer.IsReplaying && !playerTimer.IsRecordingReplay && isTimerBlocked)
                            {
                                ReplayPlay(player);
                            }
                            else
                            {
                                if (!isTimerBlocked && (player.PlayerPawn!.Value.MoveType.HasFlag(MoveType_t.MOVETYPE_OBSERVER) || player.PlayerPawn.Value.ActualMoveType.HasFlag(MoveType_t.MOVETYPE_OBSERVER))) SetMoveType(player, MoveType_t.MOVETYPE_WALK);
                            }
                        }

                        if (playerTimer.TicksSinceLastCmd < cmdCooldown) playerTimer.TicksSinceLastCmd++;
                        if (playerTimer.TicksSinceLastRankUpdate < 511) playerTimer.TicksSinceLastRankUpdate++;
                    }
                }
            }
            catch (Exception ex)
            {
                if (ex.Message != "Invalid game event") SharpTimerError($"Error in TimerOnTick: {ex.StackTrace}");
            }
        }

        private string GetMainMapInfoLine(PlayerTimerInfo playerTimer)
        {
           return !playerTimer.IsReplaying
                        ? $"<font class='fontSize-s stratum-bold-italic' color='gray'>" +

                          $"{playerTimer.CachedPB} " +
                          $"({playerTimer.CachedMapPlacement})" +
                          $"{(RankIconsEnabled ? $" |</font> <img src='{playerTimer.RankHUDIcon}'><font class='fontSize-s stratum-bold-italic' color='gray'>" : "")}" +
                          $"{(enableStyles ? $" | {GetNamedStyle(playerTimer.currentStyle)}" : "")}" +
                          $"{((MapTierHudEnabled && currentMapTier != null) ? $" | Tier: {currentMapTier}" : "")}" +
                          $"{((MapTypeHudEnabled && currentMapType != null) ? $" | {currentMapType}" : "")}" +
                          $"{((MapNameHudEnabled && currentMapType == null && currentMapTier == null) ? $" | {currentMapName}" : "")}" +
                          $"</font>"

                        : $" <font class='fontSize-s stratum-bold-italic' color='gray'>{playerTimer.ReplayHUDString}</font>";
        }

        private string GetBonusInfoLine(PlayerTimerInfo playerTimer)
        {
            var currentBonusNumber = playerTimer.CurrentZoneInfo.CurrentBonusNumber;

            if (currentBonusNumber != 0)
            {
                var cachedBonusInfo = playerTimer.CachedBonusInfo.FirstOrDefault(x => x.Key == currentBonusNumber);

                return !playerTimer.IsReplaying
                        ? $"<font class='fontSize-s stratum-bold-italic' color='gray'>" +
                          $"{(cachedBonusInfo.Value != null ? $"{FormatTime(cachedBonusInfo.Value.PbTicks)}" : "Unranked")}" +
                          $"{(cachedBonusInfo.Value != null ? $" ({cachedBonusInfo.Value.Placement})" : "")}</font>" +
                          $"<font class='fontSize-s stratum-bold-italic' color='gray'>" +
                          $"{(enableStyles ? $" | {GetNamedStyle(playerTimer.currentStyle)}" : "")}" +
                          $" | Bonus #{currentBonusNumber} </font>"
                        : $" <font class='fontSize-s stratum-bold-italic' color='gray'>{playerTimer.ReplayHUDString}</font>";
            }
            else
            {
                return GetMainMapInfoLine(playerTimer);
            }
        }

        public void SpectatorOnTick(CCSPlayerController player)
        {
            if (!IsAllowedSpectator(player)) return;

            try
            {
                var target = specTargets[player.Pawn.Value!.ObserverServices!.ObserverTarget.Index];
                if (playerTimers.TryGetValue(target.Slot, out PlayerTimerInfo? playerTimer) && IsAllowedPlayer(target))
                {
                    bool isTimerRunning = playerTimer.IsTimerRunning;
                    bool isBonusTimerRunning = playerTimer.IsBonusTimerRunning;
                    int timerTicks = playerTimer.TimerTicks;
                    PlayerButtons? playerButtons = target.Buttons;
                    Vector playerSpeed = target.PlayerPawn!.Value!.AbsVelocity;

                    bool keyEnabled = !playerTimer.HideKeys && !playerTimer.IsReplaying && keysOverlayEnabled;
                    bool hudEnabled = !playerTimer.HideTimerHud && hudOverlayEnabled;

                    string formattedPlayerVel = Math.Round(use2DSpeed ? playerSpeed.Length2D()
                                                                        : playerSpeed.Length())
                                                                        .ToString("0000");
                    int playerVel = int.Parse(formattedPlayerVel);
                    string secondaryHUDcolorDynamic = "LimeGreen";
                    int[] velocityThresholds = { 349, 699, 1049, 1399, 1749, 2099, 2449, 2799, 3149, 3499 };
                    string[] hudColors = { "LimeGreen", "Lime", "GreenYellow", "Yellow", "Gold", "Orange", "DarkOrange", "Tomato", "OrangeRed", "Red", "Crimson" };

                    for (int i = 0; i < velocityThresholds.Length; i++)
                    {
                        if (playerVel < velocityThresholds[i])
                        {
                            secondaryHUDcolorDynamic = hudColors[i];
                            break;
                        }
                    }

                    string playerVelColor = useDynamicColor ? secondaryHUDcolorDynamic : secondaryHUDcolor;
                    string formattedPlayerPre = Math.Round(ParseVector(playerTimer.PreSpeed ?? "0 0 0").Length2D()).ToString("000");
                    string playerTime = FormatTime(timerTicks);
                    string playerBonusTime = FormatTime(playerTimer.BonusTimerTicks);
                    bool showMoreHud = playerTimers.TryGetValue(player.Slot, out var viewerTimer) && viewerTimer.ShowMoreHud;
                    string moreHudPrimaryColor = viewerTimer != null ? GetMoreHudPrimaryColor(viewerTimer) : primaryHUDcolor;
                    string moreHudSecondaryColor = viewerTimer != null ? GetMoreHudSecondaryColor(viewerTimer) : secondaryHUDcolor;
                    string moreHudTertiaryColor = viewerTimer != null ? GetMoreHudTertiaryColor(viewerTimer) : tertiaryHUDcolor;
                    string compactTimerLine = BuildCompactTimerTextPlain(
                        isBonusTimerRunning ? playerBonusTime : isTimerRunning ? playerTime : FormatTime(0),
                        GetCompactRunProgress(playerTimer),
                        formattedPlayerVel);
                    string timerLine = isBonusTimerRunning
                                        ? showMoreHud
                                            ? $" <font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Bonus #{playerTimer.BonusStage} Timer:</font> <font class='fontSize-l horizontal-center' color='{moreHudPrimaryColor}'>{playerBonusTime}</font> <br>"
                                            : string.Empty
                                        : isTimerRunning
                                            ? showMoreHud
                                                ? $" <font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Timer: </font><font class='fontSize-l horizontal-center' color='{moreHudPrimaryColor}'>{playerTime}</font> <font color='gray' class='fontSize-s stratum-bold-italic'>({GetPlayerPlacement(target)})</font>{((playerTimer.CurrentMapStage != 0 && useStageTriggers == true) ? $" <font color='gray' class='fontSize-s stratum-bold-italic'> {playerTimer.CurrentMapStage}/{stageTriggerCount}</font>" : "")} <br>"
                                                : string.Empty
                                            : playerTimer.IsReplaying
                                                ? $" <font class='horizontal-center' color='red'>◉ REPLAY {FormatTime(playerReplays[target.Slot].CurrentPlaybackFrame)}</font> <br>"
                                                : "";

                    string veloLine = $" {(playerTimer.IsTester ? playerTimer.TesterSmolGif : "")}<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Speed:</font> {(playerTimer.IsReplaying ? "<font class=''" : "<font class='fontSize-l horizontal-center'")} color='{moreHudSecondaryColor}'>{formattedPlayerVel}</font><font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'> u/s</font> <font class='fontSize-s stratum-bold-italic' color='gray'>({formattedPlayerPre} u/s)</font>{(playerTimer.IsTester ? playerTimer.TesterSmolGif : "")} <br>";

                    string syncLine = $"<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Sync:</font> <font class='fontSize-l horizontal-center color='{moreHudSecondaryColor}'>{playerTimer.Sync}%</font> <br>";

                    string infoLine = "";
                    if (playerTimer.CurrentZoneInfo.InBonusStartZone)
                    {
                        infoLine = GetBonusInfoLine(playerTimer);
                    }
                    else
                    {
                        infoLine = GetMainMapInfoLine(playerTimer);
                    }

                    string keysLineNoHtml = $"{(hudEnabled ? "<br>" : "")}<font class='fontSize-ml stratum-bold-mono' color='{moreHudTertiaryColor}'>{((playerButtons & PlayerButtons.Moveleft) != 0 ? "A" : "_")} " +
                                            $"{((playerButtons & PlayerButtons.Forward) != 0 ? "W" : "_")} " +
                                            $"{((playerButtons & PlayerButtons.Moveright) != 0 ? "D" : "_")} " +
                                            $"{((playerButtons & PlayerButtons.Back) != 0 ? "S" : "_")} " +
                                            $"{((playerButtons & PlayerButtons.Jump) != 0 ? "J" : "_")} " +
                                            $"{((playerButtons & PlayerButtons.Duck) != 0 ? "C" : "_")}";

                    string trackedTimesHud = GetTrackedTimesHud(player);
                    string hudContent = (hudEnabled ? timerLine +
                                        (showMoreHud && VelocityHudEnabled ? veloLine : "") +
                                        (showMoreHud && StrafeHudEnabled && !playerTimer.IsReplaying ? syncLine : "") +
                                        (showMoreHud ? infoLine : "") : "") +
                                        (keyEnabled && !playerTimer.IsReplaying ? keysLineNoHtml : "") +
                                        ((playerTimer.IsTester && !playerTimer.IsReplaying) ? playerTimer.TesterBigGif : "") +
                                        ((playerTimer.IsVip && !playerTimer.IsTester && !playerTimer.IsReplaying) ? $"<br><img src='https://files.catbox.moe/{playerTimer.VipBigGif}.gif'><br>" : "") +
                                        ((playerTimer.IsReplaying && playerTimer.VipReplayGif != "x") ? playerTimer.VipReplayGif : "") +
                                        trackedTimesHud;

                    if (hudEnabled && !showMoreHud)
                    {
                        player.PrintToCenter(compactTimerLine);
                    }
                    else if (!string.IsNullOrEmpty(hudContent))
                    {
                        player.PrintToCenterHtml(hudContent);
                    }
                }
            }
            catch (Exception ex)
            {
                if (ex.Message != "Invalid game event") SharpTimerError($"Error in SpectatorOnTick: {ex.Message}");
            }
        }

        private string GetTrackedTimesHud(CCSPlayerController viewer)
        {
            if (!playerTimers.TryGetValue(viewer.Slot, out var viewerTimer) || viewerTimer.TrackedTimeTargetSlot < 0)
                return string.Empty;

            if (!TryGetTrackedTimeTarget(viewerTimer.TrackedTimeTargetSlot, out var target, out var targetTimer))
            {
                viewerTimer.TrackedTimeTargetSlot = -1;
                return string.Empty;
            }

            var trackedRun = GetTrackedRunSummary(targetTimer);
            var trackedPb = GetTrackedPbSummary(targetTimer);
            var trackedProgress = GetTrackedProgressSummary(targetTimer);

            var progressLine = string.IsNullOrEmpty(trackedProgress)
                ? string.Empty
                : $"<font class='fontSize-s stratum-bold-italic' color='gray'>{trackedProgress}</font><br>";

            string moreHudPrimaryColor = GetMoreHudPrimaryColor(viewerTimer);
            string moreHudTertiaryColor = GetMoreHudTertiaryColor(viewerTimer);

            return
                "<br>" +
                $"<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Tracking:</font> " +
                $"<font class='fontSize-s stratum-bold-italic' color='{moreHudPrimaryColor}'>{target.PlayerName}</font><br>" +
                $"<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>Run:</font> " +
                $"<font class='fontSize-l horizontal-center' color='{moreHudPrimaryColor}'>{trackedRun}</font><br>" +
                $"<font class='fontSize-s stratum-bold-italic' color='{moreHudTertiaryColor}'>PB:</font> " +
                $"<font class='fontSize-s stratum-bold-italic' color='gray'>{trackedPb}</font><br>" +
                progressLine;
        }

        private string BuildCompactTimerTextPlain(string timeText, string progressText, string speedText)
        {
            return string.IsNullOrEmpty(progressText)
                ? $"{timeText} | {speedText} u/s"
                : $"{timeText} | {speedText} u/s | {progressText}";
        }

        private string GetCompactRunProgress(PlayerTimerInfo playerTimer)
        {
            if (playerTimer.IsBonusTimerRunning)
                return $"B{playerTimer.BonusStage}";

            if (useStageTriggers && stageTriggerCount > 0)
            {
                var currentStage = Math.Max(playerTimer.CurrentMapStage, 0);
                return $"{currentStage}/{stageTriggerCount}";
            }

            return string.Empty;
        }
    }
}
