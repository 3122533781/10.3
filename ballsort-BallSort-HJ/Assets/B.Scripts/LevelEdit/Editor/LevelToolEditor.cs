using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Util;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using _02.Scripts.LevelEdit;

namespace _02.Scripts.LevelEdit.Editor
{
    public enum EditType
    {
        Default,
        Special
    }

    public class LevelToolEditor : EditorWindow
    {
        private static int toolHeight = 800;
        private static int toolWidth = 1120;

        private int _currentLevel = 1;
        private LevelConfig _levelAsset;
        private SpecialLevelConfig _specialLevelAsset;
        private LevelData _levelData;
        private GridLayoutGroup _panel;
        private PipeLevelEdit _pipePrefab;
        private List<BallType> _ballTypeList;
        private List<PipeLevelEdit> _pipeList = new List<PipeLevelEdit>();
        private static EditType _type;


        #region UI 字段（原有不变）
        private Vector2 _scrollView;
        private PipeNumber _pipeNumber;
        private PipeCapacity _pipeCapacity;
        private string _rewardCoin;
        private int _rewardCoinCount;
        private string _randomStep;
        private int _randomStepCount;
        private bool _isBlindBox;
        #endregion


        private List<LevelData> GetConfigGroup()
        {
            return EditType.Default == _type ? _levelAsset.All : _specialLevelAsset.All;
        }


        [MenuItem("工具/关卡编辑器/默认关卡")]
        public static void EditAsset1()
        {
            _type = EditType.Default;
            EditAsset();
        }

        [MenuItem("工具/关卡编辑器/特殊关卡")]
        public static void EditAsset2()
        {
            _type = EditType.Special;
            EditAsset();
        }


        private static void EditAsset()
        {
            EditorSceneManager.OpenScene("Assets/01.Scenes/DefaultLevelEdit.unity", OpenSceneMode.Single);
            EditorWindow editorWin = GetWindowWithRect(typeof(LevelToolEditor),
                new Rect(new Vector2(0, 0), new Vector2(toolWidth, toolHeight)));
            editorWin.titleContent = new GUIContent("关卡编辑器");
            editorWin.Show();
            editorWin.minSize = new Vector2(toolWidth, toolHeight); // 锁定窗口尺寸，避免挤压
        }

        private void OnEnable()
        {
            LoadData();
            Init();
        }


        private void LoadData()
        {
            if (_type == EditType.Default)
            {
                var path = $"Assets/Resources/LevelConfig.asset";
                _levelAsset = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
                if (!_levelAsset)
                {
                    var asset = CreateInstance<LevelConfig>();
                    AssetDatabase.CreateAsset(asset, path);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    _levelAsset = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
                }
            }
            else
            {
                var path = $"Assets/Resources/SpecialLevelConfig.asset";
                _specialLevelAsset = AssetDatabase.LoadAssetAtPath<SpecialLevelConfig>(path);
                if (!_specialLevelAsset)
                {
                    var asset = CreateInstance<SpecialLevelConfig>();
                    AssetDatabase.CreateAsset(asset, path);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    _specialLevelAsset = AssetDatabase.LoadAssetAtPath<SpecialLevelConfig>(path);
                }
            }
        }

        private void Init()
        {
            _panel = GameObject.Find("Canvas/Bg/Panel")?.GetComponent<GridLayoutGroup>();
            _pipePrefab = GameObject.Find("Pipe")?.GetComponent<PipeLevelEdit>();

            if (GetConfigGroup().Count == 0)
            {
                NewLevel();
            }
            else
            {
                _levelData = GetConfigGroup()[_currentLevel - 1];
            }

            _ballTypeList = new List<BallType>();
            for (int i = 0; i < 11; i++)
            {
                _ballTypeList.Add(BallType.ID1);
            }

            Refresh();
        }


        private void NewLevel(PipeNumber number = PipeNumber.None, PipeCapacity capacity = PipeCapacity.None)
        {
            _levelData = new LevelData();
            GetConfigGroup().Add(_levelData);
            _levelData.InitNewLevelData(GetConfigGroup().Count, number, capacity);
            Refresh();
        }


        private void Refresh()
        {
            RemovePipe();
            ResetPerp();
            SpawnPipe();
            SetGridLayOut(_pipeCapacity);
        }

        private void ResetPerp()
        {
            _randomStep = "";
            _randomStepCount = 0;
            _currentLevel = _levelData?.levelId ?? 1;
            _pipeNumber = _levelData?.pipeNumber ?? PipeNumber.Number5;
            _pipeCapacity = _levelData?.GetPipeCapacity() ?? PipeCapacity.Capacity3;
            _isBlindBox = _levelData?.blindBox ?? false;
        }


        #region EditUI（仅修改 canfull 相关：解决遮挡+保存）
        private void OnGUI()
        {
            if (_levelData == null)
            {
                GUILayout.Label("请先创建或选择关卡", GUILayout.Width(200));
                if (GUILayout.Button("创建新关卡", GUILayout.Width(120)))
                {
                    NewLevel();
                }
                return;
            }

            ShowLevelList();
            ShowTop();
            ShowBottom();
            ShowContent();
        }

        private void ShowTop()
        {
            GUILayout.BeginArea(new Rect(0, 0, 800, 22), new GUIStyle(GUI.skin.box));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"-总关卡:{GetConfigGroup().Count}    当前关卡:{_levelData.levelId}");
            if (GUILayout.Button("新建关卡")) NewLevel();
            if (GUILayout.Button("保存关卡")) SaveLevel();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void RandomFunc(int randomCount)
        {
            if (_pipeList.Count <= 3) return;

            foreach (var t in _pipeList) t.CleanBall();

            var randomTypeList = new List<BallType>();
            for (int i = 0; i < _pipeList.Count - 2; i++)
            {
                if (_type == EditType.Special && i == 0)
                {
                    randomTypeList.Add(BallType.Coin);
                }
                else if (_type == EditType.Special && i == 1)
                {
                    randomTypeList.Add(BallType.Money);
                }
                else
                {
                    var randomType = (BallType)Random.Range(1, 10);
                    while (randomTypeList.Contains(randomType))
                    {
                        randomType = (BallType)Random.Range(1, 10);
                    }
                    randomTypeList.Add(randomType);
                }
                _pipeList[i].FullBall(new BallData(randomTypeList[i]));
            }

            for (int i = 0; i < randomCount; i++)
            {
                RandomStep();
            }
        }

        private void ShowBottom()
        {
            // 原有逻辑不变，仅调整宽度避免遮挡
            GUILayout.BeginArea(new Rect(140, 430, toolWidth - 160, 300), new GUIStyle(GUI.skin.box));
            GUILayout.BeginHorizontal();
            GUILayout.Label("管子数量:");
            _pipeNumber = (PipeNumber)EditorGUILayout.EnumPopup(_pipeNumber);
            GUILayout.Label("管子容量:");
            _pipeCapacity = (PipeCapacity)EditorGUILayout.EnumPopup(_pipeCapacity);
            if (GUILayout.Button("生成管子"))
            {
                RemovePipe();
                _levelData.InitNewLevelData(_currentLevel, _pipeNumber, _pipeCapacity);
                SpawnPipe();
                SetGridLayOut(_pipeCapacity);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(20);
            GUILayout.BeginHorizontal();
            GUILayout.Label("奖励金币数量:", GUILayout.Width(80));
            _rewardCoin = GUILayout.TextField(_rewardCoin, GUILayout.Width(80));
            int.TryParse(_rewardCoin, out _rewardCoinCount);
            GUILayout.Space(10);
            GUILayout.Label("是否盲盒:", GUILayout.Width(60));
            _isBlindBox = GUILayout.Toggle(_isBlindBox, "");
            _levelData.blindBox = _isBlindBox;
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("随机步数:", GUILayout.Width(80));
            _randomStep = GUILayout.TextField(_randomStep, GUILayout.Width(80));
            int.TryParse(_randomStep, out _randomStepCount);
            GUILayout.Space(10);
            if (GUILayout.Button("确认随机")) RandomFunc(_randomStepCount);
            GUILayout.Space(10);
            if (GUILayout.Button("自动生成")) AutoMove();
            GUILayout.EndHorizontal();

            // 批量生成逻辑不变
            GUILayout.Space(20);
            GUILayout.BeginHorizontal();
            GUILayout.Label("循环几次:", GUILayout.Width(80));
            _spawnLevelCountStr = GUILayout.TextField(_spawnLevelCountStr, GUILayout.Width(80));
            int.TryParse(_spawnLevelCountStr, out _spawnLevelCount);
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("关卡", GUILayout.Width(80));
            GUILayout.Label("管子数量", GUILayout.Width(80));
            GUILayout.Label("管子容量", GUILayout.Width(80));
            GUILayout.Label("随机步数", GUILayout.Width(80));
            GUILayout.Label("是否盲盒", GUILayout.Width(80));
            GUILayout.Space(10);
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("关卡1", GUILayout.Width(80));
            _pipeNumber1 = (PipeNumber)EditorGUILayout.EnumPopup(_pipeNumber1, GUILayout.Width(80));
            _pipeCapacity1 = (PipeCapacity)EditorGUILayout.EnumPopup(_pipeCapacity1, GUILayout.Width(80));
            _randomStep1 = GUILayout.TextField(_randomStep1, GUILayout.Width(80));
            int.TryParse(_randomStep1, out _randomStepCount1);
            GUILayout.Space(15);
            _isBlindBox1 = GUILayout.Toggle(_isBlindBox1, "", GUILayout.Width(80));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("关卡2", GUILayout.Width(80));
            _pipeNumber2 = (PipeNumber)EditorGUILayout.EnumPopup(_pipeNumber2, GUILayout.Width(80));
            _pipeCapacity2 = (PipeCapacity)EditorGUILayout.EnumPopup(_pipeCapacity2, GUILayout.Width(80));
            _randomStep2 = GUILayout.TextField(_randomStep2, GUILayout.Width(80));
            int.TryParse(_randomStep2, out _randomStepCount2);
            GUILayout.Space(15);
            _isBlindBox2 = GUILayout.Toggle(_isBlindBox2, "", GUILayout.Width(80));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("关卡3", GUILayout.Width(80));
            _pipeNumber3 = (PipeNumber)EditorGUILayout.EnumPopup(_pipeNumber3, GUILayout.Width(80));
            _pipeCapacity3 = (PipeCapacity)EditorGUILayout.EnumPopup(_pipeCapacity3, GUILayout.Width(80));
            _randomStep3 = GUILayout.TextField(_randomStep3, GUILayout.Width(80));
            int.TryParse(_randomStep3, out _randomStepCount3);
            GUILayout.Space(15);
            _isBlindBox3 = GUILayout.Toggle(_isBlindBox3, "", GUILayout.Width(80));
            GUILayout.EndHorizontal();

            if (GUILayout.Button("确认生成"))
            {
                for (int i = 0; i < _spawnLevelCount; i++)
                {
                    NewLevel(_pipeNumber1, _pipeCapacity1);
                    _levelData.blindBox = _isBlindBox1;
                    RandomFunc(_randomStepCount1);
                    AutoMove();

                    NewLevel(_pipeNumber2, _pipeCapacity2);
                    _levelData.blindBox = _isBlindBox2;
                    RandomFunc(_randomStepCount2);
                    AutoMove();

                    NewLevel(_pipeNumber3, _pipeCapacity3);
                    _levelData.blindBox = _isBlindBox3;
                    RandomFunc(_randomStepCount3);
                    AutoMove();
                }
            }
            GUILayout.EndArea();
        }

        // 批量生成参数（原有不变）
        private int _spawnLevelCount;
        private string _spawnLevelCountStr;
        private int _randomStepCount1;
        private bool _isBlindBox1;
        private string _randomStep1;
        private PipeNumber _pipeNumber1;
        private PipeCapacity _pipeCapacity1;
        private int _randomStepCount2;
        private bool _isBlindBox2;
        private string _randomStep2;
        private PipeNumber _pipeNumber2;
        private PipeCapacity _pipeCapacity2;
        private int _randomStepCount3;
        private bool _isBlindBox3;
        private string _randomStep3;
        private PipeNumber _pipeNumber3;
        private PipeCapacity _pipeCapacity3;


        /// <summary>
        /// 核心修改：1. 扩大内容区域解决canfull遮挡 2. 修改后标记保存
        /// </summary>
        private void ShowContent()
        {
            // 关键：扩大内容区域宽度（660→900），左侧偏移（140→100），确保canfull控件可见
            GUILayout.BeginArea(new Rect(100, 30, 900, 400), new GUIStyle(GUI.skin.box));

            for (int i = 0; i < _levelData.GetPipeCount(); i++)
            {
                GUILayout.BeginHorizontal();

                // 1. 管子编号
                GUILayout.Label($"试管{i + 1}", GUILayout.Width(40));

                // 2. 球类型选择（原有逻辑）
                GUILayout.Label("要添加的球:", GUILayout.Width(80));
                var currentPipe = _pipeList[i];
                var currentPipeData = currentPipe._pipeData;
                if (i < _ballTypeList.Count)
                {
                    _ballTypeList[i] = (BallType)EditorGUILayout.EnumPopup(_ballTypeList[i], GUILayout.Width(80));
                }
                else
                {
                    _ballTypeList.Add(BallType.ID1);
                    _ballTypeList[i] = (BallType)EditorGUILayout.EnumPopup(BallType.ID1, GUILayout.Width(80));
                }

                // 3. 专属类型编辑（原有逻辑+保存标记）
                GUILayout.Label("专属类型:", GUILayout.Width(80));
                var currentExclusiveType = currentPipeData.exclusiveType;
                var newExclusiveType = (Typeexclusive)EditorGUILayout.EnumPopup(currentExclusiveType, GUILayout.Width(100));
                if (newExclusiveType != currentExclusiveType)
                {
                    currentPipeData.exclusiveType = newExclusiveType;
                    MarkAssetDirty(); // 标记保存
                }

                // 4. 是否激活编辑（原有逻辑+保存标记）
                GUILayout.Label("是否激活:", GUILayout.Width(80));
                var currentIsActive = currentPipeData.isactive;
                var newIsActive = (IsActive)EditorGUILayout.EnumPopup(currentIsActive, GUILayout.Width(100));
                if (newIsActive != currentIsActive)
                {
                    currentPipeData.isactive = newIsActive;
                    MarkAssetDirty(); // 标记保存
                }

                // 5. canfull 编辑（核心：可见+保存）
                GUILayout.Label("是否满球:", GUILayout.Width(80));
                var currentCanFull = currentPipeData.canfull;
                var newCanFull = (CanFull)EditorGUILayout.EnumPopup(currentCanFull, GUILayout.Width(100));
                if (newCanFull != currentCanFull)
                {
                    currentPipeData.canfull = newCanFull;
                    MarkAssetDirty(); // 关键：修改后标记保存，确保canfull变更生效
                }

                // 6. 添加/删除球按钮（原有逻辑）
                if (GUILayout.Button("添加", GUILayout.Width(60)))
                {
                    currentPipe.AddBall(new BallData(_ballTypeList[i]));
                }
                if (GUILayout.Button("删除", GUILayout.Width(60)))
                {
                    currentPipe.DeleteBall();
                }

                GUILayout.EndHorizontal();
                GUILayout.Space(15);
            }

            GUILayout.EndArea();
        }

        // 辅助方法：标记Asset为Dirty（避免重复代码，不新增功能）
        private void MarkAssetDirty()
        {
            if (_type == EditType.Default && _levelAsset != null)
                EditorUtility.SetDirty(_levelAsset);
            else if (_type == EditType.Special && _specialLevelAsset != null)
                EditorUtility.SetDirty(_specialLevelAsset);
        }

        private void ShowLevelList()
        {
            // 缩小关卡列表宽度，给内容区腾空间（134→80）
            GUILayout.BeginArea(new Rect(10, 30, 80, 480), new GUIStyle(GUI.skin.box));
            _scrollView = GUILayout.BeginScrollView(_scrollView, GUILayout.Width(70));
            foreach (var levelData in GetConfigGroup())
            {
                if (GUILayout.Button("关卡" + levelData.levelId, GUILayout.Width(60), GUILayout.Height(30)))
                {
                    _currentLevel = levelData.levelId;
                    _levelData = levelData;
                    Refresh();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        #endregion


        private void SetGridLayOut(PipeCapacity pipeCapacity)
        {
            if (_panel != null)
            {
                _panel.cellSize = UtilClass.GetPipeSize(pipeCapacity);
            }
        }

        private void SpawnPipe()
        {
            if (_levelData == null || _panel == null || _pipePrefab == null) return;

            for (int i = 0; i < _levelData.GetPipeCount(); i++)
            {
                var spawnPipe = Instantiate(_pipePrefab, _panel.gameObject.transform);
                spawnPipe.Init(_levelData.pipeDataList[i]);
                spawnPipe.name = $"Pipe_{i + 1}";
                _pipeList.Add(spawnPipe);
            }
        }

        private void RemovePipe()
        {
            foreach (var pipe in _pipeList.Where(pipe => pipe))
            {
                DestroyImmediate(pipe.gameObject);
            }
            _pipeList.Clear();
        }

        private bool CheckIsCanSave()
        {
            if (_levelData == null || _levelData.pipeDataList == null) return false;

            var allBallType = new Dictionary<BallType, int>();
            foreach (var pipeData in _levelData.pipeDataList)
            {
                for (int i = 0; i < pipeData.ballDataStack.Count; i++)
                {
                    var data = pipeData.ballDataStack.GetDataByIndex(i);
                    if (allBallType.ContainsKey(data.type))
                    {
                        allBallType[data.type]++;
                    }
                    else
                    {
                        allBallType.Add(data.type, 1);
                    }
                }
            }

            foreach (var dic in allBallType)
            {
                if (dic.Value != (int)_pipeCapacity)
                {
                    EditorUtility.DisplayDialog("关卡检测不通过",
                        $"球数量不匹配  管子容量为{(int)_pipeCapacity}   {dic.Key}共有{dic.Value}颗",
                        "确定");
                    return false;
                }
            }
            return true;
        }

        private void SaveLevel()
        {
            if (!CheckIsCanSave()) return;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (_type == EditType.Default && _levelAsset != null)
            {
                EditorUtility.SetDirty(_levelAsset);
            }
            else if (_type == EditType.Special && _specialLevelAsset != null)
            {
                EditorUtility.SetDirty(_specialLevelAsset);
            }
        }


        // 原有随机步数、自动移动逻辑不变
        private void RandomStep()
        {
            var tempBallList = new Stack<BallData>();
            foreach (var t in _pipeList)
            {
                if (t.PeekBall())
                {
                    var obj = t._ballLevelEdits.Peek();
                    tempBallList.Push(obj.ballData);
                    t.DeleteBall();
                }
            }

            while (tempBallList.Count > 0)
            {
                var randomPipe = _pipeList[Random.Range(0, _pipeList.Count)];
                var canAdd = CanAddBallToAllPipe(tempBallList.Peek());

                if (randomPipe.CanPushBallLimit(tempBallList.Peek()) && canAdd)
                {
                    var addBall = tempBallList.Pop();
                    randomPipe.AddBall(addBall);
                }
                else if (canAdd == false)
                {
                    var addBall = tempBallList.Pop();
                    randomPipe.AddBall(addBall);
                }
            }
        }

        private void AutoMove()
        {
            var tempBallList = new Stack<BallData>();
            for (int i = 1; i <= 2; i++)
            {
                var pipe = _pipeList[_pipeList.Count - i];
                while (pipe._ballLevelEdits.Count > 0)
                {
                    if (pipe.PeekBall())
                    {
                        var obj = pipe._ballLevelEdits.Peek();
                        tempBallList.Push(obj.ballData);
                        pipe.DeleteBall();
                    }
                }
            }

            while (tempBallList.Count > 0)
            {
                var randomPipe = _pipeList[Random.Range(0, _pipeList.Count - 2)];
                if (randomPipe._pipeData.CanPushBall())
                {
                    var addBall = tempBallList.Pop();
                    randomPipe.AddBall(addBall);
                }
            }
        }

        private bool CanAddBallToAllPipe(BallData data)
        {
            var res = false;
            foreach (var pipeLevelEdit in _pipeList)
            {
                if (pipeLevelEdit.CanPushBallLimit(data))
                {
                    res = true;
                    break;
                }
            }
            return res;
        }
    }
}