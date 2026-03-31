using SldWorks;
using SwConst;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace NDwgAutoTool.Dim4
{
    public class Dim4Service
    {
        private readonly Action<string>? _log;

        [DllImport("ole32.dll", CharSet = CharSet.Unicode)]
        private static extern int CLSIDFromProgID(string progId, out Guid clsid);

        [DllImport("oleaut32.dll")]
        private static extern int GetActiveObject(ref Guid rclsid, IntPtr reserved, [MarshalAs(UnmanagedType.IUnknown)] out object ppunk);

        public Dim4Service(Action<string>? log = null)
        {
            _log = log;
        }

        private void Log(string message)
        {
            _log?.Invoke(message);
        }

        public SldWorks.SldWorks? GetApplication()
        {
            try
            {
                Guid clsid;
                int hr = CLSIDFromProgID("SldWorks.Application", out clsid);
                if (hr != 0)
                    return null;

                object obj;
                hr = GetActiveObject(ref clsid, IntPtr.Zero, out obj);
                if (hr != 0 || obj == null)
                    return null;

                return obj as SldWorks.SldWorks;
            }
            catch
            {
                return null;
            }
        }

        public ModelDoc2? GetActiveModel()
        {
            var swApp = GetApplication();
            if (swApp == null)
                return null;

            return swApp.ActiveDoc as ModelDoc2;
        }

        public DrawingDoc? GetActiveDrawing()
        {
            var model = GetActiveModel();
            if (model == null)
                return null;

            if (model.GetType() != (int)swDocumentTypes_e.swDocDRAWING)
                return null;

            return model as DrawingDoc;
        }

        public List<Dim4NoteInfo> GetCharacteristicNotesInDrawing()
        {
            List<Dim4NoteInfo> result = new List<Dim4NoteInfo>();

            DrawingDoc? drawing = GetActiveDrawing();
            if (drawing == null)
                return result;

            View view = drawing.GetFirstView();
            while (view != null)
            {
                object annObj = view.GetFirstAnnotation3();

                while (annObj != null)
                {
                    Annotation? ann = annObj as Annotation;
                    if (ann == null)
                        break;

                    string text = "";
                    double x = 0;
                    double y = 0;

                    try
                    {
                        object specific = ann.GetSpecificAnnotation();
                        Note? swNote = specific as Note;

                        if (swNote != null)
                            text = swNote.GetText() ?? "";
                        else
                            text = ann.GetName() ?? "";
                    }
                    catch
                    {
                    }

                    int charNo = ExtractCharacteristicNumberFromNote(text);

                    if (charNo >= 0)
                    {
                        try
                        {
                            double[]? pos = ann.GetPosition() as double[];
                            if (pos != null && pos.Length >= 2)
                            {
                                x = pos[0];
                                y = pos[1];
                            }
                        }
                        catch
                        {
                        }

                        result.Add(new Dim4NoteInfo
                        {
                            Text = text,
                            Name = ann.GetName() ?? "",
                            ViewName = view.Name ?? "",
                            X = x,
                            Y = y,
                            CharacteristicNumber = charNo
                        });
                    }

                    try
                    {
                        annObj = ann.GetNext3();
                    }
                    catch
                    {
                        break;
                    }
                }

                view = view.GetNextView();
            }

            return result;
        }

        public int ExtractCharacteristicNumberFromNote(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return -1;

            Match m = Regex.Match(text, @"\{(\d+)\}");
            if (m.Success && int.TryParse(m.Groups[1].Value, out int result))
                return result;

            return -1;
        }

        public List<Dim4DimensionInfo> GetDimensionsInDrawing()
        {
            List<Dim4DimensionInfo> result = new List<Dim4DimensionInfo>();

            DrawingDoc? drawing = GetActiveDrawing();
            if (drawing == null)
                return result;

            View? sheetView = drawing.GetFirstView();
            if (sheetView == null)
                return result;

            View? view = sheetView.GetNextView();

            while (view != null)
            {
                object[]? dims = view.GetDisplayDimensions() as object[];

                if (dims != null)
                {
                    foreach (object obj in dims)
                    {
                        DisplayDimension? dispDim = obj as DisplayDimension;
                        if (dispDim == null)
                            continue;

                        string fullName = "";
                        double x = 0;
                        double y = 0;
                        double nominalMm = 0;
                        bool isRef = false;
                        string displayText = "";

                        try
                        {
                            Annotation? ann = dispDim.GetAnnotation();
                            if (ann != null)
                            {
                                double[]? pos = ann.GetPosition() as double[];
                                if (pos != null && pos.Length >= 2)
                                {
                                    x = pos[0];
                                    y = pos[1];
                                }
                            }
                        }
                        catch
                        {
                        }

                        Dimension? d = null;

                        try
                        {
                            d = dispDim.GetDimension2(0) as Dimension;
                            if (d != null)
                                fullName = d.FullName ?? "";
                        }
                        catch
                        {
                        }

                        try
                        {
                            displayText = dispDim.GetText(5) ?? "";
                        }
                        catch
                        {
                            displayText = "";
                        }

                        isRef = IsReferenceDimensionText(displayText);

                        try
                        {
                            if (d != null)
                                nominalMm = Math.Abs(d.SystemValue) * 1000.0;
                        }
                        catch
                        {
                            nominalMm = 0;
                        }

                        if (nominalMm == 0)
                            nominalMm = ExtractNominalMmFromDisplayText(displayText);

                        result.Add(new Dim4DimensionInfo
                        {
                            ViewName = view.Name ?? "",
                            FullName = fullName,
                            X = x,
                            Y = y,
                            NominalMm = nominalMm,
                            IsRef = isRef,
                            DisplayText = displayText
                        });
                    }
                }

                view = view.GetNextView();
            }

            return result;
        }

        public bool IsReferenceDimensionText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string cleaned = text.ToUpperInvariant().Replace(" ", "");
            return cleaned.Contains("REF");
        }

        public double ExtractNominalMmFromDisplayText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return 0;

            string cleaned = text.ToUpperInvariant().Replace("REF", "").Trim();

            Match m = Regex.Match(cleaned, @"[-+]?\d+(\.\d+)?");
            if (m.Success && double.TryParse(m.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double value))
                return value;

            return 0;
        }

        public string ProcessCharacteristic4(bool reverse)
        {
            DrawingDoc? drawing = GetActiveDrawing();
            if (drawing == null)
                return "No active drawing.";

            ModelDoc2? model = GetActiveModel();
            if (model == null)
                return "No active drawing model.";

            List<Dim4NoteInfo> notes = GetCharacteristicNotesInDrawing();
            Dim4NoteInfo? char4 = notes.FirstOrDefault(n => n.CharacteristicNumber == 4);

            if (char4 == null)
                return "Characteristic {4} not found.";

            Log($"Dim4: found {{4}} at X={char4.X:F4}, Y={char4.Y:F4}, current view='{char4.ViewName}'");

            List<Dim4DimensionInfo> dimsBefore = GetDimensionsInDrawing();
            string? targetViewName = FindBestDim4TargetView(char4, dimsBefore);

            if (string.IsNullOrWhiteSpace(targetViewName))
                return "Could not find a valid target view with exactly 2 dimensions.";

            Log($"Dim4: chosen target view -> {targetViewName}");

            bool cleared = ClearRefFromDimensionsInView(targetViewName);

            try { model.GraphicsRedraw2(); } catch { }

            List<Dim4DimensionInfo> dimsAfterClear = GetDimensionsInDrawing();
            List<Dim4DimensionInfo> targetViewDims = dimsAfterClear
                .Where(d => string.Equals(d.ViewName, targetViewName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (targetViewDims.Count != 2)
                return $"Expected exactly 2 dimensions in target view '{targetViewName}', but found {targetViewDims.Count}.";

            Dim4DimensionInfo smaller = targetViewDims[0].NominalMm <= targetViewDims[1].NominalMm ? targetViewDims[0] : targetViewDims[1];
            Dim4DimensionInfo larger = targetViewDims[0].NominalMm > targetViewDims[1].NominalMm ? targetViewDims[0] : targetViewDims[1];

            Log($"Dim4: smaller={smaller.NominalMm}, larger={larger.NominalMm}");

            Dim4DimensionInfo targetForChar4 = reverse ? larger : smaller;
            Dim4DimensionInfo targetForRef = reverse ? smaller : larger;

            bool refSet = SetDimensionTextToRef(targetForRef);

            try { model.GraphicsRedraw2(); } catch { }

            List<Dim4DimensionInfo> dimsAfterRef = GetDimensionsInDrawing();
            Dim4DimensionInfo? finalTargetForChar4 = dimsAfterRef.FirstOrDefault(d =>
                string.Equals(d.FullName, targetForChar4.FullName, StringComparison.OrdinalIgnoreCase));

            if (finalTargetForChar4 == null)
                return "REF was updated, but target dimension could not be found afterward.";

            bool moved = MoveCharacteristic4ToDimensionTopLeft(char4, finalTargetForChar4, targetViewName);

            try { model.GraphicsRedraw2(); } catch { }

            if (moved && refSet)
            {
                if (reverse)
                    return "Done. {4} attached to larger dimension, smaller dimension marked REF.";
                else
                    return "Done. {4} attached to smaller dimension, larger dimension marked REF.";
            }

            if (!cleared && !moved && !refSet)
                return "Failed to clear old REF, move {4}, and set new REF.";

            if (!moved && !refSet)
                return "Old REF may be cleared, but moving {4} and setting REF failed.";

            if (!moved)
                return "REF updated, but moving {4} failed.";

            if (!refSet)
                return "Moved {4}, but setting REF failed.";

            return "Done with warnings.";
        }

        private string? FindBestDim4TargetView(Dim4NoteInfo char4, List<Dim4DimensionInfo> allDims)
        {
            var candidates = allDims
                .GroupBy(d => d.ViewName)
                .Where(g => !string.IsNullOrWhiteSpace(g.Key) && g.Count() == 2)
                .Select(g => new
                {
                    ViewName = g.Key,
                    Dimensions = g.ToList(),
                    CenterX = g.Average(x => x.X),
                    CenterY = g.Average(x => x.Y)
                })
                .ToList();

            Log($"Dim4: candidate views with exactly 2 dimensions -> {candidates.Count}");

            foreach (var c in candidates)
            {
                Log($"Dim4: candidate view '{c.ViewName}' center=({c.CenterX:F4},{c.CenterY:F4})");
            }

            if (candidates.Count == 0)
                return null;

            if (candidates.Count == 1)
                return candidates[0].ViewName;

            return candidates
                .OrderBy(c => Distance(char4.X, char4.Y, c.CenterX, c.CenterY))
                .First()
                .ViewName;
        }

        private double Distance(double x1, double y1, double x2, double y2)
        {
            double dx = x1 - x2;
            double dy = y1 - y2;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private bool ClearRefFromDimensionsInView(string viewName)
        {
            bool anyProcessed = false;

            DrawingDoc? drawing = GetActiveDrawing();
            if (drawing == null)
                return false;

            View? sheetView = drawing.GetFirstView();
            if (sheetView == null)
                return false;

            View? view = sheetView.GetNextView();

            while (view != null)
            {
                if (!string.Equals(view.Name, viewName, StringComparison.OrdinalIgnoreCase))
                {
                    view = view.GetNextView();
                    continue;
                }

                object[]? dims = view.GetDisplayDimensions() as object[];
                if (dims == null)
                    return false;

                foreach (object obj in dims)
                {
                    DisplayDimension? dispDim = obj as DisplayDimension;
                    if (dispDim == null)
                        continue;

                    try
                    {
                        string current = dispDim.GetText(5) ?? "";
                        string cleaned = RemoveRefSuffix(current);

                        if (!string.Equals(current, cleaned, StringComparison.Ordinal))
                            dispDim.SetText(5, cleaned);

                        anyProcessed = true;
                    }
                    catch
                    {
                    }
                }

                return anyProcessed;
            }

            return false;
        }

        private string RemoveRefSuffix(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            return Regex.Replace(text, @"\s+REF\s*$", "", RegexOptions.IgnoreCase).TrimEnd();
        }

        private bool MoveCharacteristic4ToDimensionTopLeft(Dim4NoteInfo char4, Dim4DimensionInfo targetDim, string targetViewName)
        {
            ModelDoc2? model = GetActiveModel();
            if (model == null)
                return false;

            DrawingDoc? drawing = GetActiveDrawing();
            if (drawing == null)
                return false;

            View? targetView = FindViewByName(drawing, targetViewName);
            if (targetView == null)
                return false;

            Annotation? char4Annotation = FindCharacteristic4AnnotationAnywhere(drawing);
            if (char4Annotation == null)
                return false;

            try
            {
                model.ClearSelection2(true);

                bool viewSelected = model.Extension.SelectByID2(
                    targetViewName,
                    "DRAWINGVIEW",
                    0, 0, 0,
                    false,
                    0,
                    null,
                    0);

                Log($"Dim4: target view '{targetViewName}' selected before moving {{4}} -> {viewSelected}");

                string dimText = targetDim.DisplayText ?? "";
                string cleanText = RemoveRefSuffix(dimText).Trim();

                double xOffset = 0.0045 + (cleanText.Length * 0.0007);
                double yOffset = 0.0055;

                double newX = targetDim.X - xOffset;
                double newY = targetDim.Y + yOffset;

                char4Annotation.SetPosition(newX, newY, 0);

                try
                {
                    char4Annotation.SetLeader3(
                        (int)swLeaderStyle_e.swNO_LEADER,
                        0,
                        false,
                        false,
                        false,
                        false);
                }
                catch
                {
                }

                model.ClearSelection2(true);
                model.GraphicsRedraw2();
                model.WindowRedraw();

                Log($"Dim4: {{4}} moved to X={newX:F4}, Y={newY:F4} in target view '{targetViewName}'");
                return true;
            }
            catch
            {
                return false;
            }
        }

        private Annotation? FindCharacteristic4AnnotationAnywhere(DrawingDoc drawing)
        {
            View? view = drawing.GetFirstView();

            while (view != null)
            {
                object annObj = view.GetFirstAnnotation3();

                while (annObj != null)
                {
                    Annotation? ann = annObj as Annotation;
                    if (ann == null)
                        break;

                    string text = "";

                    try
                    {
                        object specific = ann.GetSpecificAnnotation();
                        Note? swNote = specific as Note;

                        if (swNote != null)
                            text = swNote.GetText() ?? "";
                        else
                            text = ann.GetName() ?? "";
                    }
                    catch
                    {
                    }

                    if (ExtractCharacteristicNumberFromNote(text) == 4)
                        return ann;

                    try
                    {
                        annObj = ann.GetNext3();
                    }
                    catch
                    {
                        break;
                    }
                }

                view = view.GetNextView();
            }

            return null;
        }

        private View? FindViewByName(DrawingDoc drawing, string viewName)
        {
            View? view = drawing.GetFirstView();

            while (view != null)
            {
                if (string.Equals(view.Name, viewName, StringComparison.OrdinalIgnoreCase))
                    return view;

                view = view.GetNextView();
            }

            return null;
        }

        private bool SetDimensionTextToRef(Dim4DimensionInfo targetDim)
        {
            DrawingDoc? drawing = GetActiveDrawing();
            if (drawing == null)
                return false;

            View? sheetView = drawing.GetFirstView();
            if (sheetView == null)
                return false;

            View? view = sheetView.GetNextView();

            while (view != null)
            {
                if (!string.Equals(view.Name, targetDim.ViewName, StringComparison.OrdinalIgnoreCase))
                {
                    view = view.GetNextView();
                    continue;
                }

                object[]? dims = view.GetDisplayDimensions() as object[];
                if (dims == null)
                {
                    view = view.GetNextView();
                    continue;
                }

                foreach (object obj in dims)
                {
                    DisplayDimension? dispDim = obj as DisplayDimension;
                    if (dispDim == null)
                        continue;

                    string fullName = "";
                    try
                    {
                        Dimension? d = dispDim.GetDimension2(0) as Dimension;
                        if (d != null)
                            fullName = d.FullName ?? "";
                    }
                    catch
                    {
                    }

                    if (!string.Equals(fullName, targetDim.FullName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    try
                    {
                        string current = dispDim.GetText(5) ?? "";
                        string baseText = RemoveRefSuffix(current).Trim();
                        dispDim.SetText(5, baseText + " REF");
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                }

                view = view.GetNextView();
            }

            return false;
        }
    }
}