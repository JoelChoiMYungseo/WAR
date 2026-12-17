#if UNITY_EDITOR
using System.Diagnostics;
using UnityEditor;
using UnityEngine;

// 메뉴 Window > Git 로 여는 읽기 전용 Git 창. 브랜치/최근 커밋/변경 파일만 보여준다.
// (push·commit 같은 쓰기 명령은 일부러 넣지 않았다.)
public class GitStatusWindow : EditorWindow
{
    string branch = "", log = "", status = "";
    Vector2 scroll;

    [MenuItem("Window/Git")]
    static void Open() { var w = GetWindow<GitStatusWindow>("Git"); w.Refresh(); }

    void OnEnable() { Refresh(); }
    void OnFocus() { Refresh(); }

    static string Git(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("git", args)
            {
                WorkingDirectory = Application.dataPath, // Assets 폴더 → 상위 저장소를 git이 찾는다
                RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8
            };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                return o.TrimEnd();
            }
        }
        catch (System.Exception e) { return "git 실행 실패: " + e.Message; }
    }

    void Refresh()
    {
        branch = Git("branch --show-current");
        log = Git("log -15 --pretty=format:%h%x09%ad%x09%s --date=format:%m-%d_%H:%M");
        status = Git("status --short .");
        Repaint();
    }

    void OnGUI()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label("브랜치: " + branch, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("새로고침", EditorStyles.toolbarButton)) Refresh();
        }
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("최근 커밋", EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(log, EditorStyles.textArea, GUILayout.MinHeight(220));
        int n = string.IsNullOrEmpty(status) ? 0 : status.Split('\n').Length;
        EditorGUILayout.LabelField("변경된 파일 (WAR 안) : " + n, EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(string.IsNullOrEmpty(status) ? "(깨끗함)" : status,
            EditorStyles.textArea, GUILayout.MinHeight(200));
        EditorGUILayout.EndScrollView();
    }
}
#endif
