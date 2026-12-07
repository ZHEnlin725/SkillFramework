using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkillFramework.Editor
{
    public sealed class BuffEditorWindow : EditorWindow
    {
        private const float LabelWidth = 134f;
        private const float HeaderHeight = 24f;
        private const float RowHeight = 25f;
        private const double SecondsPerFrame = 1d / LogicTime.FramesPerSecond;

        [SerializeField] private BuffConfig config;
        private SerializedObject serializedConfig;
        private Vector2 timelineScroll;
        private Vector2 inspectorScroll;
        private float pixelsPerFrame = 8f;
        private int selectedClip = -1;
        private int dragControl;
        private int dragUndoGroup;
        private int dragStart;
        private int dragDuration;
        private float dragMouseX;
        private bool resizing;

        private readonly List<PreviewCommand> previewCommands = new();
        private PreviewHost host;
        private BuffController controller;
        private BuffInstance instance;
        private SkillContext source;
        private int previewFrame;
        private bool playing;
        private double nextFrameTime;

        [MenuItem("SkillFramework/Buff Editor", priority = 101)]
        private static void OpenWindow()
        {
            Open(Selection.activeObject as BuffConfig);
        }

        internal static void Open(BuffConfig asset)
        {
            BuffEditorWindow window = GetWindow<BuffEditorWindow>("Buff Timeline");
            window.minSize = new Vector2(500f, 400f);
            if (asset != null)
            {
                window.SetConfig(asset);
            }
        }

        private void OnEnable()
        {
            serializedConfig = config != null ? new SerializedObject(config) : null;
            Undo.undoRedoPerformed += OnUndoRedo;
            ResetPreview();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            controller?.Clear();
            controller = null;
        }

        private void OnUndoRedo()
        {
            ResetPreview();
            Repaint();
        }

        private void SetConfig(BuffConfig asset)
        {
            config = asset;
            serializedConfig = asset != null ? new SerializedObject(asset) : null;
            selectedClip = -1;
            ResetPreview();
        }

        private void OnGUI()
        {
            BuffConfig nextConfig = (BuffConfig)EditorGUILayout.ObjectField("Buff", config, typeof(BuffConfig), false);
            if (nextConfig != config)
            {
                SetConfig(nextConfig);
            }

            if (serializedConfig == null || config == null)
            {
                EditorGUILayout.HelpBox("Select a Buff Config to edit its timeline.", MessageType.Info);
                return;
            }

            serializedConfig.Update();
            SerializedProperty clips = serializedConfig.FindProperty(BuffConfig.ClipsPropertyName);
            DrawToolbar(clips);
            DrawTimeline(clips);
            // IMGUI 会为 MinHeight 补齐同值的最大高度，导致滚动区无法纵向拉伸。
            inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll, GUILayout.ExpandHeight(true));
            DrawInspector(clips);
            DrawPreviewStatus();
            EditorGUILayout.EndScrollView();

            if (serializedConfig.ApplyModifiedProperties())
            {
                ResetPreview();
            }
        }

        private void DrawToolbar(SerializedProperty clips)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Add Clip", EditorStyles.toolbarButton))
                {
                    GenericMenu menu = new GenericMenu();
                    foreach (Type type in GetClipTypes())
                    {
                        menu.AddItem(new GUIContent(GetClipTypeName(type)), false, () => AddClip(type));
                    }

                    menu.ShowAsContext();
                }

                using (new EditorGUI.DisabledScope(selectedClip < 0 || selectedClip >= clips.arraySize))
                {
                    if (GUILayout.Button("Remove Clip", EditorStyles.toolbarButton))
                    {
                        clips.DeleteArrayElementAtIndex(selectedClip);
                        selectedClip = Mathf.Min(selectedClip, clips.arraySize - 1);
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label("Zoom", EditorStyles.miniLabel);
                pixelsPerFrame = GUILayout.HorizontalSlider(pixelsPerFrame, 2f, 24f, GUILayout.Width(85f));
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(playing ? "Pause" : "Play", EditorStyles.toolbarButton))
                {
                    if (!playing && instance?.IsActive != true)
                    {
                        Seek(0);
                    }

                    playing = !playing;
                    nextFrameTime = EditorApplication.timeSinceStartup;
                }

                if (GUILayout.Button("Step", EditorStyles.toolbarButton))
                {
                    playing = false;
                    AdvancePreview();
                }

                if (GUILayout.Button("Reset", EditorStyles.toolbarButton))
                {
                    ResetPreview();
                }

                if (GUILayout.Button("Reapply", EditorStyles.toolbarButton))
                {
                    AddPreviewCommand(true);
                }

                using (new EditorGUI.DisabledScope(instance?.IsActive != true))
                {
                    if (GUILayout.Button("Dispel", EditorStyles.toolbarButton))
                    {
                        AddPreviewCommand(false);
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label("Frame", EditorStyles.miniLabel);
                int frame = EditorGUILayout.DelayedIntField(previewFrame, GUILayout.Width(54f));
                if (frame != previewFrame)
                {
                    Seek(frame);
                }
            }
        }

        private static List<Type> GetClipTypes()
        {
            List<Type> types = new();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<BuffClipConfig>())
            {
                if (!type.IsAbstract && !type.IsGenericType &&
                    type.IsDefined(typeof(SerializableAttribute), false) &&
                    type.GetConstructor(Type.EmptyTypes) != null)
                {
                    types.Add(type);
                }
            }

            types.Sort((left, right) => string.CompareOrdinal(GetClipTypeName(left), GetClipTypeName(right)));
            return types;
        }

        private static string GetClipTypeName(Type type)
        {
            const string suffix = nameof(BuffClipConfig);
            string name = type.Name;
            if (name.EndsWith(suffix, StringComparison.Ordinal) && name.Length > suffix.Length)
            {
                name = name.Substring(0, name.Length - suffix.Length);
            }

            return ObjectNames.NicifyVariableName(name);
        }

        private void AddClip(Type type)
        {
            if (serializedConfig == null || config == null)
            {
                return;
            }

            serializedConfig.Update();
            SerializedProperty clips = serializedConfig.FindProperty(BuffConfig.ClipsPropertyName);
            var clip = (BuffClipConfig)Activator.CreateInstance(type);
            clip.StartFrame = Mathf.Clamp(previewFrame, 0, Mathf.Max(0, config.DurationFrames - 1));
            selectedClip = clips.arraySize;
            clips.arraySize++;
            clips.GetArrayElementAtIndex(selectedClip).managedReferenceValue = clip;

            serializedConfig.ApplyModifiedProperties();
            ResetPreview();
            Repaint();
        }

        private void DrawInspector(SerializedProperty clips)
        {
            int duration;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(serializedConfig.FindProperty(nameof(BuffConfig.BuffId)));
                SerializedProperty durationProperty = serializedConfig.FindProperty(nameof(BuffConfig.DurationFrames));
                EditorGUILayout.PropertyField(durationProperty);
                duration = Mathf.Max(1, durationProperty.intValue);
                if (durationProperty.intValue != duration)
                {
                    durationProperty.intValue = duration;
                }
                SerializedProperty maxStacks = serializedConfig.FindProperty(nameof(BuffConfig.MaxStacks));
                EditorGUILayout.PropertyField(maxStacks);
                if (maxStacks.intValue < 1)
                {
                    maxStacks.intValue = 1;
                }
                EditorGUILayout.PropertyField(serializedConfig.FindProperty(nameof(BuffConfig.StackPolicy)));
                EditorGUILayout.PropertyField(serializedConfig.FindProperty(nameof(BuffConfig.ShareStacksAcrossSources)));
            }

            if (selectedClip < 0 || selectedClip >= clips.arraySize)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                SerializedProperty clip = clips.GetArrayElementAtIndex(selectedClip);
                if (clip.managedReferenceValue is not BuffClipConfig clipConfig)
                {
                    EditorGUILayout.HelpBox("The clip configuration is missing.", MessageType.Warning);
                    return;
                }

                EditorGUILayout.LabelField(clipConfig.DisplayName, EditorStyles.boldLabel);
                SerializedProperty trigger = clip.FindPropertyRelative(nameof(BuffClipConfig.Trigger));
                using (new EditorGUI.DisabledScope(!clipConfig.SupportsRemovalTrigger))
                {
                    EditorGUILayout.PropertyField(trigger);
                }
                if (!clipConfig.SupportsRemovalTrigger && trigger.intValue != (int)BuffTrigger.Timeline)
                {
                    EditorGUILayout.HelpBox("This clip requires a timeline trigger.", MessageType.Warning);
                    if (GUILayout.Button("Use Timeline Trigger"))
                    {
                        trigger.intValue = (int)BuffTrigger.Timeline;
                    }
                }

                if (trigger.intValue == (int)BuffTrigger.Timeline)
                {
                    DrawClipTiming(clip, clipConfig.SupportsInterval, duration);
                }

                DrawClipFields(clip);
            }
        }

        private static void DrawClipTiming(SerializedProperty clip, bool supportsInterval, int duration)
        {
            SerializedProperty start = clip.FindPropertyRelative(nameof(BuffClipConfig.StartFrame));
            SerializedProperty length = clip.FindPropertyRelative(nameof(BuffClipConfig.DurationFrames));
            SerializedProperty untilEnds = clip.FindPropertyRelative(nameof(BuffClipConfig.UntilBuffEnds));
            EditorGUILayout.PropertyField(start);
            EditorGUILayout.PropertyField(untilEnds);
            using (new EditorGUI.DisabledScope(untilEnds.boolValue))
            {
                EditorGUILayout.PropertyField(length);
            }

            start.intValue = Mathf.Clamp(start.intValue, 0, duration - 1);
            length.intValue = Mathf.Clamp(length.intValue, 1, duration - start.intValue);
            if (supportsInterval)
            {
                SerializedProperty interval = clip.FindPropertyRelative(nameof(BuffClipConfig.IntervalFrames));
                EditorGUILayout.PropertyField(interval);
                interval.intValue = Mathf.Max(0, interval.intValue);
            }
        }

        // 片段实现自行声明业务字段，时间轴只单独绘制通用时间字段。
        private static void DrawClipFields(SerializedProperty clip)
        {
            SerializedProperty field = clip.Copy();
            SerializedProperty end = field.GetEndProperty();
            if (!field.NextVisible(true) || SerializedProperty.EqualContents(field, end) || field.depth <= clip.depth)
            {
                return;
            }

            do
            {
                switch (field.name)
                {
                    case nameof(BuffClipConfig.Trigger):
                    case nameof(BuffClipConfig.StartFrame):
                    case nameof(BuffClipConfig.DurationFrames):
                    case nameof(BuffClipConfig.UntilBuffEnds):
                    case nameof(BuffClipConfig.IntervalFrames):
                        break;
                    default:
                        EditorGUILayout.PropertyField(field, true);
                        break;
                }
            }
            while (field.NextVisible(false) && !SerializedProperty.EqualContents(field, end) && field.depth > clip.depth);
        }

        private void DrawTimeline(SerializedProperty clips)
        {
            int duration = Mathf.Max(1, serializedConfig.FindProperty(nameof(BuffConfig.DurationFrames)).intValue);
            int visibleEnd = Mathf.Max(PreviewEndFrame(), duration);
            float width = Mathf.Max(position.width - 22f, LabelWidth + visibleEnd * pixelsPerFrame + 82f);
            float height = HeaderHeight + Mathf.Max(1, clips.arraySize) * RowHeight + 4f;
            float viewportHeight = Mathf.Clamp(height + 18f, 95f, Mathf.Max(95f, position.height * 0.46f));
            timelineScroll = EditorGUILayout.BeginScrollView(timelineScroll, GUILayout.Height(viewportHeight));
            Rect rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            EditorGUI.DrawRect(rect, new Color(0.15f, 0.16f, 0.18f));

            int gridStep = pixelsPerFrame < 5f ? 20 : pixelsPerFrame < 10f ? 10 : 5;
            int leftFrame = Mathf.Max(0, (int)((timelineScroll.x - LabelWidth) / pixelsPerFrame));
            int rightFrame = Mathf.Min(visibleEnd, Mathf.CeilToInt((timelineScroll.x + position.width) / pixelsPerFrame));
            for (int frame = leftFrame / gridStep * gridStep; frame <= rightFrame; frame += gridStep)
            {
                float x = FrameX(rect, frame);
                EditorGUI.DrawRect(new Rect(x, rect.y + 17f, 1f, rect.height - 17f), new Color(1f, 1f, 1f, 0.13f));
                GUI.Label(new Rect(x + 2f, rect.y, 55f, 18f), frame.ToString(), EditorStyles.miniLabel);
            }

            for (int i = 0; i < clips.arraySize; i++)
            {
                DrawTimelineClip(rect, clips.GetArrayElementAtIndex(i), i, duration, leftFrame, rightFrame);
            }

            float endX = FrameX(rect, duration);
            EditorGUI.DrawRect(new Rect(endX, rect.y, 1f, rect.height), new Color(0.9f, 0.44f, 0.43f, 0.8f));
            float playheadX = FrameX(rect, previewFrame);
            EditorGUI.DrawRect(new Rect(playheadX, rect.y, 2f, rect.height), new Color(1f, 0.77f, 0.25f));

            Rect ruler = new Rect(FrameX(rect, 0), rect.y, rect.width - LabelWidth, HeaderHeight);
            HandleRuler(ruler, rect, visibleEnd);
            EditorGUILayout.EndScrollView();
        }

        private void DrawTimelineClip(Rect timeline, SerializedProperty clip, int index, int duration, int leftFrame, int rightFrame)
        {
            if (clip.managedReferenceValue is not BuffClipConfig clipConfig)
            {
                float rowY = timeline.y + HeaderHeight + index * RowHeight;
                Rect missingLabel = new Rect(timeline.x + 5f, rowY, LabelWidth - 10f, RowHeight);
                if (GUI.Button(missingLabel, "Missing Clip", EditorStyles.label))
                {
                    selectedClip = index;
                }

                return;
            }

            BuffTrigger trigger = (BuffTrigger)clip.FindPropertyRelative(nameof(BuffClipConfig.Trigger)).intValue;
            SerializedProperty startProperty = clip.FindPropertyRelative(nameof(BuffClipConfig.StartFrame));
            SerializedProperty durationProperty = clip.FindPropertyRelative(nameof(BuffClipConfig.DurationFrames));
            bool untilEnds = clip.FindPropertyRelative(nameof(BuffClipConfig.UntilBuffEnds)).boolValue;
            int start = Mathf.Clamp(startProperty.intValue, 0, duration - 1);
            int length = untilEnds ? duration - start : Mathf.Clamp(durationProperty.intValue, 1, duration - start);
            SerializedProperty keyProperty = clip.FindPropertyRelative("Key");
            string key = keyProperty?.propertyType == SerializedPropertyType.String ? keyProperty.stringValue : null;
            bool timelineTrigger = trigger == BuffTrigger.Timeline;
            float y = timeline.y + HeaderHeight + index * RowHeight;
            Rect row = new Rect(timeline.x, y, timeline.width, RowHeight);
            if (index == selectedClip || index % 2 == 0)
            {
                EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, index == selectedClip ? 0.13f : 0.04f));
            }

            Rect label = new Rect(row.x + 5f, y + 3f, LabelWidth - 10f, RowHeight - 6f);
            string title = string.IsNullOrEmpty(key) ? clipConfig.DisplayName : $"{clipConfig.DisplayName} · {key}";
            if (GUI.Button(label, new GUIContent(title, title), EditorStyles.label))
            {
                selectedClip = index;
            }

            float x = FrameX(timeline, timelineTrigger ? start : duration);
            float width = timelineTrigger ? Mathf.Max(6f, length * pixelsPerFrame) : 64f;
            Rect bar = new Rect(x, y + 4f, width, RowHeight - 8f);
            EditorGUI.DrawRect(bar, ClipColor(clipConfig.GetType()));
            if (!timelineTrigger)
            {
                GUI.Label(bar, trigger.ToString(), EditorStyles.miniLabel);
            }
            else if (clipConfig.SupportsInterval)
            {
                int interval = clip.FindPropertyRelative(nameof(BuffClipConfig.IntervalFrames)).intValue;
                DrawTriggerMarkers(timeline, bar, start, length, interval, leftFrame, rightFrame);
            }

            Rect handle = new Rect(bar.xMax - Mathf.Min(6f, bar.width * 0.5f), bar.y, Mathf.Min(6f, bar.width * 0.5f), bar.height);
            HandleClipInput(index, startProperty, durationProperty, start, length, duration, bar, handle, timelineTrigger, untilEnds);
        }

        private void DrawTriggerMarkers(Rect timeline, Rect bar, int start, int length, int interval, int leftFrame, int rightFrame)
        {
            int markerStep = interval > 0 ? interval * Mathf.Max(1, Mathf.CeilToInt(3f / (interval * pixelsPerFrame))) : length;
            int firstMarker = start + Mathf.Max(0, (leftFrame - start) / markerStep) * markerStep;
            int lastMarker = Mathf.Min(start + length - 1, rightFrame);
            for (long frame = firstMarker; frame <= lastMarker; frame += markerStep)
            {
                EditorGUI.DrawRect(new Rect(FrameX(timeline, (int)frame), bar.y + 1f, 1f, bar.height - 2f), Color.white);
            }
        }

        private void HandleClipInput(int index, SerializedProperty start, SerializedProperty length, int firstFrame,
            int frameCount, int duration, Rect bar, Rect handle, bool canDrag, bool untilEnds)
        {
            if (canDrag && !untilEnds)
            {
                EditorGUIUtility.AddCursorRect(handle, MouseCursor.ResizeHorizontal);
            }

            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event input = Event.current;
            switch (input.GetTypeForControl(control))
            {
                case EventType.MouseDown when input.button == 0 && bar.Contains(input.mousePosition):
                    selectedClip = index;
                    if (canDrag)
                    {
                        GUIUtility.hotControl = control;
                        dragControl = control;
                        dragMouseX = input.mousePosition.x;
                        dragStart = firstFrame;
                        dragDuration = frameCount;
                        resizing = !untilEnds && handle.Contains(input.mousePosition);
                        Undo.IncrementCurrentGroup();
                        dragUndoGroup = Undo.GetCurrentGroup();
                        Undo.SetCurrentGroupName("Edit Buff Clip");
                    }
                    input.Use();
                    break;
                case EventType.MouseDrag when dragControl == control:
                    int delta = Mathf.RoundToInt((input.mousePosition.x - dragMouseX) / pixelsPerFrame);
                    if (resizing)
                    {
                        length.intValue = Mathf.Clamp(dragDuration + delta, 1, duration - dragStart);
                    }
                    else
                    {
                        start.intValue = Mathf.Clamp(dragStart + delta, 0, duration - (untilEnds ? 1 : dragDuration));
                    }
                    input.Use();
                    break;
                case EventType.MouseUp when dragControl == control:
                    GUIUtility.hotControl = 0;
                    dragControl = 0;
                    Undo.CollapseUndoOperations(dragUndoGroup);
                    input.Use();
                    break;
            }
        }

        private void HandleRuler(Rect ruler, Rect timeline, int end)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event input = Event.current;
            switch (input.GetTypeForControl(control))
            {
                case EventType.MouseDown when input.button == 0 && ruler.Contains(input.mousePosition):
                    GUIUtility.hotControl = control;
                    Seek(Mathf.Clamp(Mathf.RoundToInt((input.mousePosition.x - FrameX(timeline, 0)) / pixelsPerFrame), 0, end));
                    input.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control:
                    Seek(Mathf.Clamp(Mathf.RoundToInt((input.mousePosition.x - FrameX(timeline, 0)) / pixelsPerFrame), 0, end));
                    input.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == control:
                    GUIUtility.hotControl = 0;
                    input.Use();
                    break;
            }
        }

        private float FrameX(Rect timeline, int frame) => timeline.x + LabelWidth + frame * pixelsPerFrame;

        private static Color ClipColor(Type type)
        {
            // 根据类型名生成稳定颜色，新片段无需登记颜色分支。
            uint hash = 0;
            foreach (char character in type.FullName)
            {
                hash = unchecked(hash * 31 + character);
            }

            return Color.HSVToRGB((hash % 360) / 360f, 0.45f, 0.65f);
        }

        private void Update()
        {
            if (!playing)
            {
                return;
            }

            double now = EditorApplication.timeSinceStartup;
            int budget = 120;
            while (playing && nextFrameTime <= now && budget-- > 0)
            {
                if (previewFrame >= PreviewEndFrame())
                {
                    playing = false;
                    break;
                }

                AdvancePreview();
                nextFrameTime += SecondsPerFrame;
            }

            Repaint();
        }

        private int PreviewEndFrame()
        {
            long end = Math.Max(1, config != null ? config.DurationFrames : 1);
            foreach (PreviewCommand command in previewCommands)
            {
                if (command.Apply)
                {
                    end = Math.Max(end, (long)command.Frame + Math.Max(1, config != null ? config.DurationFrames : 1));
                }
            }

            return (int)Math.Min(end, int.MaxValue - 1L);
        }

        private void ResetPreview()
        {
            previewCommands.Clear();
            Seek(0);
        }

        // 重建隔离的预览状态，再用运行时控制器逐帧重放至目标位置。
        private void Seek(int frame)
        {
            playing = false;
            frame = Mathf.Clamp(frame, 0, PreviewEndFrame());
            controller?.Clear();
            previewFrame = 0;
            instance = null;
            host = new PreviewHost();
            controller = new BuffController(host);
            source = new SkillContext(null, 0) { ValueProvider = host };
            if (config == null)
            {
                return;
            }

            instance = controller.Apply(config, source);
            int commandIndex = 0;
            while (true)
            {
                while (commandIndex < previewCommands.Count && previewCommands[commandIndex].Frame == previewFrame)
                {
                    ExecutePreviewCommand(previewCommands[commandIndex++]);
                }

                if (previewFrame == frame)
                {
                    break;
                }

                if (instance?.IsActive != true)
                {
                    previewFrame = commandIndex < previewCommands.Count
                        ? Mathf.Min(frame, previewCommands[commandIndex].Frame)
                        : frame;
                    continue;
                }

                TickPreview();
            }
        }

        private void AdvancePreview()
        {
            if (config == null || previewFrame >= PreviewEndFrame())
            {
                return;
            }

            TickPreview();
            foreach (PreviewCommand command in previewCommands)
            {
                if (command.Frame == previewFrame)
                {
                    ExecutePreviewCommand(command);
                }
            }
        }

        private void TickPreview()
        {
            host.Frame = previewFrame;
            controller.Tick();
            previewFrame++;
        }

        // 在回拖后执行新操作时，丢弃播放头之后的旧操作记录。
        private void AddPreviewCommand(bool apply)
        {
            previewCommands.RemoveAll(command => command.Frame > previewFrame);
            var entry = new PreviewCommand(previewFrame, apply);
            previewCommands.Add(entry);
            ExecutePreviewCommand(entry);
        }

        private void ExecutePreviewCommand(PreviewCommand command)
        {
            host.Frame = command.Frame;
            if (command.Apply)
            {
                instance = controller.Apply(config, source);
            }
            else if (instance?.IsActive == true)
            {
                controller.Remove(instance);
            }
        }

        private void DrawPreviewStatus()
        {
            if (host == null)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                int layers = instance?.IsActive == true ? instance.Stacks : 0;
                int remaining = instance?.IsActive == true ? instance.RemainingFrames : 0;
                EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Stacks {layers}   Remaining {remaining} frames   Health {host.Health}");
                foreach (var attribute in host.Attributes)
                {
                    EditorGUILayout.LabelField(attribute.Key, attribute.Value.Amount.ToString("0.##"));
                }
                foreach (string line in host.Log)
                {
                    EditorGUILayout.LabelField(line, EditorStyles.miniLabel);
                }
            }
        }

        private readonly struct PreviewCommand
        {
            public readonly int Frame;
            public readonly bool Apply;

            public PreviewCommand(int frame, bool apply)
            {
                Frame = frame;
                Apply = apply;
            }
        }

        // 用模拟血量、属性和日志展示执行结果，预览操作只影响这份临时状态。
        private sealed class PreviewHost : IBuffHost, ISkillTarget, ISkillValueProvider
        {
            public int Frame;
            public long Health { get; private set; } = 100;
            public Dictionary<string, (float Amount, int Count)> Attributes { get; } = new();
            public Queue<string> Log { get; } = new();

            public void Damage(BuffInstance buff, int amount)
            {
                OnDamage(buff.Source, amount);
            }

            public void OnDamage(SkillContext context, int amount)
            {
                Health -= amount;
                Append($"Damage {amount}");
            }

            public void Heal(BuffInstance buff, int amount)
            {
                OnHeal(buff.Source, amount);
            }

            public void OnHeal(SkillContext context, int amount)
            {
                Health += amount;
                Append($"Heal {amount}");
            }

            public IBuffClipHandle AddAttribute(BuffInstance buff, string key, float amount)
            {
                Attributes.TryGetValue(key, out var value);
                Attributes[key] = (value.Amount + amount, value.Count + 1);
                Append($"{key} {amount:+0.##;-0.##;0}");
                return new PreviewHandle(() =>
                {
                    var active = Attributes[key];
                    if (active.Count == 1)
                    {
                        Attributes.Remove(key);
                    }
                    else
                    {
                        Attributes[key] = (active.Amount - amount, active.Count - 1);
                    }

                    Append($"Removed {key} {amount:+0.##;-0.##;0}");
                });
            }

            public IBuffClipHandle PlayEffect(BuffInstance buff, string key)
            {
                Append($"Started effect {key}");
                return new PreviewHandle(() => Append($"Stopped effect {key}"));
            }

            public void OnEvent(BuffInstance buff, string key) => Append($"Event {key}");

            public bool TryGet(SkillValueKey key, SkillContext context, ISkillTarget target, out float value)
            {
                value = key switch
                {
                    SkillValueKey.CasterAttack => 100f,
                    SkillValueKey.CasterCritDamage => 1.5f,
                    SkillValueKey.TargetDefense => 20f,
                    _ => 0f
                };
                return key != SkillValueKey.None;
            }

            private void Append(string message)
            {
                if (Log.Count == 16)
                {
                    Log.Dequeue();
                }

                Log.Enqueue($"[{Frame}] {message}");
            }
        }

        private sealed class PreviewHandle : IBuffClipHandle
        {
            private Action release;

            public PreviewHandle(Action release)
            {
                this.release = release;
            }

            public void Release()
            {
                Action callback = release;
                release = null;
                callback?.Invoke();
            }
        }
    }

    [CustomEditor(typeof(BuffConfig))]
    internal sealed class BuffConfigInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            if (GUILayout.Button("Open Buff Timeline"))
            {
                BuffEditorWindow.Open((BuffConfig)target);
            }

            DrawDefaultInspector();
        }
    }
}
