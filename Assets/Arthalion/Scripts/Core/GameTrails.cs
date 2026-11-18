using System;

namespace Arthalion
{
    public class QuestTrail
    {
        public string id, quest, stage, name, startName, flag, hintFlag, clearedFlag;
        public P2 start;
        public RectI area;
        public MapObject end;
        public int guardId;
    }

    [Serializable]
    public class TrailAttempt
    {
        public string id;
        public P2 lastStep;
        public bool spotted;
    }

    public partial class Game
    {
        bool CanSurveyTrail(QuestTrail trail) => CheckCond("quest:" + trail.quest + "=" + trail.stage)
            && (trail.hintFlag == null || Var(trail.hintFlag) > 0)
            && Var(trail.flag) == 0 && (trail.clearedFlag == null || Var(trail.clearedFlag) == 0);

        void RecordTrailStep(P2 from)
        {
            if (level.questTrails.Count == 0) return;
            var attempt = state.trailAttempt;
            var route = attempt == null ? null : level.questTrails.Find(t => t.id == attempt.id);
            if (route != null && CanSurveyTrail(route) && route.area.Contains(player.x, player.y)
                && attempt.lastStep == from && !(attempt.spotted && P2.Cheb(player.Pos, route.start) <= 1))
            {
                attempt.lastStep = player.Pos;
                return;
            }

            state.trailAttempt = null;
            foreach (var trail in level.questTrails)
            {
                if (P2.Cheb(player.Pos, trail.start) > 1 || !CanSurveyTrail(trail)) continue;
                state.trailAttempt = new TrailAttempt { id = trail.id, lastStep = player.Pos };
                Msg("Obejście: " + trail.name + ". Dotrzyj do celu niezauważenie.", MsgType.Quest);
                break;
            }
        }

        void TrailSpotted(Actor enemy)
        {
            var attempt = state.trailAttempt;
            if (attempt == null || attempt.spotted || !IsHostileToPlayer(enemy)) return;
            var trail = level.questTrails.Find(t => t.id == attempt.id);
            if (trail == null || !CanSurveyTrail(trail)) return;
            attempt.spotted = true;
            Msg(enemy.name + " cię zauważa. Wróć do początku obejścia, by spróbować ponownie, albo rozpraw się z zagrożeniem.", MsgType.Quest);
        }

        void ConfirmTrail(MapObject target)
        {
            var trail = level.questTrails.Find(t => t.end == target);
            if (trail == null || P2.Cheb(player.Pos, target.Pos()) > 1 || !Fov.LineOfSight(level, player.Pos, target.Pos())) return;
            if (!CanSurveyTrail(trail)) { Msg(target.name + ".", MsgType.Info); return; }
            var attempt = state.trailAttempt;
            if (attempt == null || attempt.id != trail.id || attempt.lastStep != player.Pos || attempt.spotted)
            {
                Msg("Początek obejścia: " + trail.startName + ". Przejdź stamtąd tutaj, nie dając się zauważyć.", MsgType.Info);
                return;
            }

            EndPlayerAction(50);
            if (!PlayerCanAct || state.trailAttempt != attempt || attempt.spotted || attempt.lastStep != player.Pos
                || !CanSurveyTrail(trail)) return;
            state.trailAttempt = null;
            SetVar(trail.flag, 1);
            if (trail.quest == "sq_torfun") SetVar("torfun_bypass", 1);
            Journal("Sprawdzone obejście: " + trail.name + ".");
            OnFlagHook();
        }

        bool TrailGuardDefeated(MonsterActor monster)
        {
            var trail = level.questTrails.Find(t => t.guardId == monster.spawnId);
            if (trail?.clearedFlag == null) return false;
            SetVar(trail.clearedFlag, 1);
            if (state.trailAttempt?.id == trail.id) state.trailAttempt = null;
            OnFlagHook();
            return true;
        }
    }
}
