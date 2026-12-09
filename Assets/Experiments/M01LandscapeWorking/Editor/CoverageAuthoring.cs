using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace M01GeographyStudy02
{
    // COVERAGE01: orchestration only. The existing per-cell bakes own all mesh creation.
    // Re-running a completed cell never regenerates its content.
    public static class CoverageAuthoring
    {
        private const string ReportFolder="Library/M01Coverage01";

        public static void BakeRow(int row)
        {
            if(row<1 || row>DecorationGrid.Rows) throw new ArgumentOutOfRangeException(nameof(row));
            for(int col=0;col<DecorationGrid.Columns;col++) BakeCell(DecorationGrid.Id(col,row-1));
            SectorOverlay.FrameAll();
        }

        public static void BakeCell(string cell)
        {
            cell=DecorationGrid.Canonical(cell);
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty ||
               SceneManager.GetActiveScene().path!=GeographyAuthoring.WorkingScene)
                throw new InvalidOperationException("Open the saved Mission01_Landscape_Working scene in Edit Mode before COVERAGE01.");
            string key=DecorationGrid.StorageId(cell);
            bool Has(string suffix)
            {
                var roots=SceneManager.GetActiveScene().GetRootGameObjects();
                var anchors=roots.Single(r=>r.name==GeographyAuthoring.AnchorRoot).transform;
                var parent=anchors.Find(key);
                var node=parent?parent.Find(key+suffix):null;
                return node && node.gameObject.activeInHierarchy && node.childCount>0;
            }
            string status="";
            try
            {
                // Accepted cells are intentionally excluded, even if a local scene has lost their content.
                if(cell=="B3" || cell=="B4" || cell=="B5")
                {
                    status=Has(" Baked nature") && Has(" Authored stone compositions")
                        ? "PRESERVED | previously reviewed"
                        : "REVIEW | previously reviewed cell missing a baked root; not modified";
                    return;
                }
                if(!Has(" Baked nature"))
                {
                    try { SectorNatureAuthoring.BakeNature(cell); }
                    catch(InvalidOperationException e) when(e.Message=="No nature generated; previous bake retained.")
                    {
                        status="REVIEW | no safe vegetation placement from authored plan; inspect rock/clearance masks";
                        return;
                    }
                }
                if(!Has(" Baked nature"))
                    throw new InvalidOperationException("Nature bake returned without a nonempty root: "+cell);
                if(!Has(" Authored stone compositions"))
                {
                    try { SectorNatureAuthoring.BakeStones(cell); }
                    catch(InvalidOperationException e) when(e.Message.StartsWith("No safe optional stone pocket in ",StringComparison.Ordinal))
                    {
                        status="REVIEW | forest baked, no safe stone pocket; keep meadow open pending atlas review";
                        return;
                    }
                }
                status=Has(" Authored stone compositions") ? "BAKED | N+S" : "REVIEW | N only";
            }
            catch(Exception e)
            {
                status="ERROR | "+e.GetType().Name+": "+e.Message;
                throw; // Stop on real errors; do not hide unexpected bake failures.
            }
            finally
            {
                Directory.CreateDirectory(ReportFolder);
                File.WriteAllText(Path.Combine(ReportFolder,cell+".txt"),cell+" | "+status+Environment.NewLine);
                if(status.StartsWith("BAKED",StringComparison.Ordinal) || status.StartsWith("PRESERVED",StringComparison.Ordinal))
                    Debug.Log("COVERAGE01 / "+cell+" / "+status);
                else Debug.LogWarning("COVERAGE01 / "+cell+" / "+status);
            }
        }

        public static void PrintReport()
        {
            int complete=0,review=0,missing=0;
            for(int row=0;row<DecorationGrid.Rows;row++)
            for(int col=0;col<DecorationGrid.Columns;col++)
            {
                string cell=DecorationGrid.Id(col,row);
                string file=Path.Combine(ReportFolder,cell+".txt");
                if(!File.Exists(file)) { missing++; Debug.Log("COVERAGE01 / "+cell+" / NOT RUN"); continue; }
                string line=File.ReadAllText(file).Trim();
                if(line.Contains(" | BAKED | ") || line.Contains(" | PRESERVED | ")) complete++;
                else review++;
                Debug.Log(line);
            }
            Debug.Log($"COVERAGE01: {complete} baked/preserved, {review} review/error, {missing} not run. Report is a bake record, not art approval.");
        }
    }
}
