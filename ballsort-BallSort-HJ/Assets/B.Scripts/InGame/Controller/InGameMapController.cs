using System;
using _02.Scripts.Config;
using _02.Scripts.LevelEdit;
using _02.Scripts.Util;
using Fangtang;
using ProjectSpace.Lei31Utils.Scripts.Framework.App;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace _02.Scripts.InGame.Controller
{
    public class InGameMapController : ElementBehavior<global::InGame>
    {
        private void OnEnable()
        {
            EventDispatcher.instance.Regist(AppEventType.PlayerPipeSkinChange, RefreshSKin);
        }

        private void OnDisable()
        {
            EventDispatcher.instance.UnRegist(AppEventType.PlayerPipeSkinChange, RefreshSKin);
        }

        //确保当前是最大关卡，并且没有通过特殊关卡，在判断可以进入最大关卡
        private void SetLevelType()
        {
            Game.Instance.LevelModel.CopiesType = CopiesType.Thread;
            Game.Instance.LevelModel.SetEnterLevelID(Game.Instance.LevelModel.EnterLevelID);
        }

        /// <summary>
        /// 读取新的关卡数据时，确保当前是最大关卡，并且没有通过特殊关卡，在判断可以进入最大关卡
        /// </summary>
        private void SetLevelData()
        {
            SetLevelDataByConfig(LevelConfig.Instance, Game.Instance.LevelModel.EnterLevelID);
            Context.GetModel<InGameModel>().LevelData.SetRandomCoin();

            SetSizeFitter();
            CleanAllPipe();
            InitAllPipe();
        }

        private void SetLevelDataByConfig(LevelConfig config, int enterLevel)
        {
            var isHave =
                config.TryGetConfigByID(enterLevel, out var levelData);
            if (isHave)
            {
                Context.GetModel<InGameModel>().LevelData = levelData;
            }
            else
            {
                SetLevelWhenNotF(config);
            }
        }

        private void SetLevelWhenNotF(LevelConfig config)
        {
            var newId = Random.Range(1, config.All.Count);
            var newLevelData = config.GetConfigByID(newId);
            Context.GetModel<InGameModel>().LevelData = newLevelData;
            Game.Instance.LevelModel.EnterLevelID = newId;
        }

        public void StartGame()
        {
            SetLevelType();
            SetLevelData();
        }

        #region PipeSpawn&Destory

        /// <summary>
        /// 初始化所有管子：激活的生成UI，未激活的仅存数据
        /// </summary>
        private void InitAllPipe()
        {
            var model = Context.GetModel<InGameModel>();
            var prefab = GameStage.Instance.cellPrefab;
            var pos = GameStage.Instance.spawnRectTransform;
            var pos2 = GameStage.Instance.spawnRectTransform2;
            var index = 1;
            var totalPipeCount = model.LevelData.pipeDataList.Count;
            var firstLineMaxCount = (totalPipeCount + 1) / 2; // 第一行最大管子数

            // 清空未激活管子列表，避免残留旧数据
            model.InactivePipeDataList.Clear();

            foreach (var pipeData in model.LevelData.pipeDataList)
            {
                if (pipeData.isactive == IsActive.Istrue)
                {
                    // 1. 激活状态：正常生成管子UI
                    var spawnPos = pos;
                    // 超过第一行最大数时，放到第二行
                    if (index > firstLineMaxCount && totalPipeCount > 5)
                    {
                        spawnPos = pos2;
                    }

                    var spawnObj = Instantiate(prefab, spawnPos.transform);
                    Context.Views.Add(spawnObj);
                    spawnObj.InitPipe(pipeData); // 传递完整管子数据
                    spawnObj.name = $"Pipe_Active_{index}"; // 命名区分激活状态
                    model.LevelPipeList.Add(spawnObj);
                    model.temp = model.LevelPipeList.Count; // 更新当前激活管子数
                    index++;
                }
                else
                {
                    // 2. 未激活状态：仅存数据，不生成UI
                    model.InactivePipeDataList.Add(pipeData);
                    Debug.Log($"未激活管子已存入列表，当前未激活数量：{model.InactivePipeDataList.Count}");
                }
            }

            // 生成后重建布局，确保UI位置正确
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)GameStage.Instance.spawnPanel.transform);
        }

        /// <summary>
        /// 新增方法：激活指定索引的未显示管子（从InactivePipeDataList取出并生成UI）
        /// </summary>
        /// <param name="inactiveIndex">未激活管子在列表中的索引</param>
        /// <param name="callBack">激活完成后的回调</param>
        public void ActivateInactivePipe(int inactiveIndex, Action callBack = null)
        {
            var model = Context.GetModel<InGameModel>();
            // 校验索引合法性
            if (inactiveIndex < 0 || inactiveIndex >= model.InactivePipeDataList.Count)
            {
                Debug.LogError($"激活失败：未激活管子索引 {inactiveIndex} 超出范围");
                callBack?.Invoke();
                return;
            }

            var prefab = GameStage.Instance.cellPrefab;
            var pos = GameStage.Instance.spawnRectTransform;
            var pos2 = GameStage.Instance.spawnRectTransform2;
            var totalActiveCount = model.LevelPipeList.Count;
            var totalPipeCount = model.LevelData.pipeDataList.Count;
            var firstLineMaxCount = (totalPipeCount + 1) / 2;

            // 1. 取出未激活管子数据
            var pipeData = model.InactivePipeDataList[inactiveIndex];
            // 2. 确定生成位置（按原逻辑分配到第一/二行）
            var spawnPos = pos;
            if (totalActiveCount + 1 > firstLineMaxCount && totalPipeCount > 5)
            {
                spawnPos = pos2;
            }

            // 3. 生成管子UI
            var spawnObj = Instantiate(prefab, spawnPos.transform);
            Context.Views.Add(spawnObj);
            spawnObj.InitPipe(pipeData);
            spawnObj.name = $"Pipe_Activated_{totalActiveCount + 1}"; // 命名区分激活操作
            // 4. 更新列表：从未激活列表移除，加入激活列表
            model.LevelPipeList.Add(spawnObj);
            model.InactivePipeDataList.RemoveAt(inactiveIndex);
            model.temp = model.LevelPipeList.Count;

            // 5. 重建布局，确保新生成的管子位置正确
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)GameStage.Instance.spawnPanel.transform);
            Debug.Log($"成功激活管子，当前激活数量：{model.LevelPipeList.Count}，剩余未激活数量：{model.InactivePipeDataList.Count}");

            callBack?.Invoke();
        }

        public void AddNewPipe(Action callBack)
        {
            if (!Context.GetController<InGameMatchController>().CanUseTool() &&
                Context.GetController<InGameMatchController>()._isDropAnime)
            {
                return;
            }

            var model = Context.GetModel<InGameModel>();
            var prefab = GameStage.Instance.cellPrefab;
            var pos = GameStage.Instance.spawnRectTransform;
            var pos2 = GameStage.Instance.spawnRectTransform2;
            var index = model.LevelData.pipeDataList.Count;

            // 确定新管子生成位置
            var spawnPos = pos;
            if (index > 5)
            {
                spawnPos = pos2;
            }

            var lastActivePipe = model.LevelPipeList.Count > 0
                ? model.LevelPipeList[model.LevelPipeList.Count - 1]
                : null;

            if (model.IsUseAddPipeTool() && lastActivePipe != null && lastActivePipe.CanAddPipeSize())
            {
                // 工具逻辑：增加现有管子容量
                lastActivePipe.AddPipeSize();
                callBack?.Invoke();
            }
            else if (!model.IsUseAddPipeTool())
            {
                // 正常逻辑：生成新管子（默认激活）
                var spawnObj = Instantiate(prefab, spawnPos.transform);
                Context.Views.Add(spawnObj);
                var newPipeData = new PipeData(PipeCapacity.Capacity1)
                {
                    isactive = IsActive.Istrue // 新增管子默认激活
                };
                spawnObj.InitPipe(newPipeData);
                spawnObj.isAddPipe = true;
                spawnObj.name = $"Pipe_New_{index + 1}";
                model.LevelPipeList.Add(spawnObj);
                // 同步更新关卡数据列表（可选，根据业务需求）
                model.LevelData.pipeDataList.Add(newPipeData);

                callBack?.Invoke();
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)GameStage.Instance.spawnPanel.transform);
        }

        private void CleanAllPipe()
        {
            var model = Context.GetModel<InGameModel>();
            // 1. 销毁所有激活的管子UI
            foreach (var activePipe in model.LevelPipeList)
            {
                if (activePipe != null)
                {
                    DestroyImmediate(activePipe.gameObject);
                }
            }
            // 2. 清空所有管子列表（包括未激活数据列表）
            model.LevelPipeList.Clear();
            model.InactivePipeDataList.Clear();
            model.temp = 0;

            // 3. 清空匹配控制器数据
            Context.GetController<InGameMatchController>().CleanAllData();
        }

        #endregion PipeSpawn&Destory

        #region sizeController

        private void RefreshSKin(object[] objs)
        {
            SetSizeFitter();
        }

        private void SetSizeFitter()
        {
            var model = Context.GetModel<InGameModel>();
            var spawn1Rect = (RectTransform)GameStage.Instance.spawnRectTransform.transform;
            var spawn2Rect = (RectTransform)GameStage.Instance.spawnRectTransform2.transform;
            // 管子容量：取激活管子的容量（未激活管子不影响布局）
            var pipeCapacity = model.LevelPipeList.Count > 0
                ? model.LevelPipeList[0]._pipeData.pipeCapacity
                : PipeCapacity.Capacity3;
            // 总管子数：用关卡配置的总数量（确保布局计算正确）
            var totalPipeCount = model.LevelData.pipeDataList.Count;
            var pipeConfig = UtilClass.GetSizeFitter((PipeNumber)totalPipeCount, pipeCapacity);

            // 设置管子间距（原有逻辑保留）
            float spacing = pipeConfig.pipeWSpace - pipeConfig.pipeW;
            InGameManager.Instance.root.localScale = Vector3.one;

            // 设置生成区域高度
            var pipeTotalHeight = InGameManager.Instance.pipeSizeConfig.GetTotalHigh(pipeCapacity);
            spawn1Rect.SetSizeDeltaY(pipeTotalHeight);
            // 超过5根管子时，第二行区域显示高度
            spawn2Rect.SetSizeDeltaY(totalPipeCount > 5 ? pipeTotalHeight : 0);

            // 屏幕适配：管子数量过多时缩放
            if (totalPipeCount >= 5)
            {
                InGameManager.Instance.root.localScale *=
                    pipeCapacity == PipeCapacity.Capacity5 ? 0.9f : InGameManager.Instance.scale;
                ResetSpace(); // 重新计算间距
            }

            // 重建布局确保生效
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)GameStage.Instance.spawnPanel.transform);
        }

        //根据当前比例适配间距
        private void ResetSpace()
        {
            var model = Context.GetModel<InGameModel>();
            var spacing = GameStage.Instance.spawnRectTransform.spacing;
            var totalPipeCount = model.LevelData.pipeDataList.Count;
            var oneLinePipeCount = (totalPipeCount + 1) / 2;
            // 特殊处理：5根管子时全部放第一行
            if (totalPipeCount == 5)
            {
                oneLinePipeCount = 5;
            }

            var pipeWidth = InGameManager.Instance.pipeSizeConfig.GetWidth();
            // 计算当前总宽度（含间距）
            var currentTotalWidth = pipeWidth * oneLinePipeCount + spacing * (oneLinePipeCount - 1);
            currentTotalWidth *= InGameManager.Instance.root.localScale.x;
            var screenAvailableWidth = 1080 - 20; // 屏幕可用宽度（根据实际分辨率调整）

            // 宽度溢出：减小间距
            if (currentTotalWidth - screenAvailableWidth >= 10)
            {
                var overflowWidth = currentTotalWidth - screenAvailableWidth;
                var spacingReduce = overflowWidth / oneLinePipeCount;
                GameStage.Instance.spawnRectTransform.spacing = spacing - spacingReduce;
                GameStage.Instance.spawnRectTransform2.spacing = spacing - spacingReduce;
            }
            // 宽度不足：增大间距
            else if (screenAvailableWidth - currentTotalWidth >= 10)
            {
                var missingWidth = screenAvailableWidth - currentTotalWidth;
                var spacingIncrease = missingWidth / oneLinePipeCount;
                GameStage.Instance.spawnRectTransform.spacing = spacing + spacingIncrease;
                GameStage.Instance.spawnRectTransform2.spacing = spacing + spacingIncrease;
            }
        }

        #endregion sizeController
    }
}