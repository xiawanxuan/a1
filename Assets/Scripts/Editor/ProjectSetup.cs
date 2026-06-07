using UnityEngine;
using UnityEditor;
using System.IO;

namespace MarsBase.EditorTools
{
    public class ProjectSetup : EditorWindow
    {
        [MenuItem("Mars Base/Setup/Create Project Structure")]
        public static void CreateProjectStructure()
        {
            string[] folders = new string[]
            {
                "Assets/Scripts/Core",
                "Assets/Scripts/Resources",
                "Assets/Scripts/Buildings",
                "Assets/Scripts/Terrain",
                "Assets/Scripts/UI",
                "Assets/Scripts/Camera",
                "Assets/Scripts/Input",
                "Assets/Scripts/Survival",
                "Assets/Scripts/Environment",
                "Assets/Scripts/Settings",
                "Assets/Scripts/Utilities",
                "Assets/Prefabs/Buildings",
                "Assets/Prefabs/UI",
                "Assets/Prefabs/Effects",
                "Assets/Materials",
                "Assets/Materials/Terrain",
                "Assets/Materials/Buildings",
                "Assets/Textures",
                "Assets/Textures/Terrain",
                "Assets/Textures/UI",
                "Assets/Audio",
                "Assets/Audio/Music",
                "Assets/Audio/SFX",
                "Assets/Scenes",
                "Assets/UI",
                "Assets/UI/Icons",
                "Assets/ScriptableObjects",
                "Assets/ScriptableObjects/Buildings",
                "Assets/ScriptableObjects/Resources"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    Debug.Log("Created folder: " + folder);
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("项目结构创建完成", "所有必要的文件夹已创建。", "确定");
        }

        [MenuItem("Mars Base/Setup/Create Building Data Assets")]
        public static void CreateBuildingDataAssets()
        {
            string folderPath = "Assets/ScriptableObjects/Buildings";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string[] buildingNames = System.Enum.GetNames(typeof(MarsBase.Buildings.BuildingType));

            foreach (string name in buildingNames)
            {
                string assetPath = folderPath + "/" + name + ".asset";
                if (!File.Exists(assetPath))
                {
                    var data = ScriptableObject.CreateInstance<MarsBase.Buildings.BuildingData>();
                    data.displayName = name;
                    AssetDatabase.CreateAsset(data, assetPath);
                    Debug.Log("Created building data: " + name);
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("建筑数据创建完成", "所有建筑数据资源已创建。", "确定");
        }

        [MenuItem("Mars Base/Setup/Generate Terrain")]
        public static void GenerateTerrain()
        {
            MarsBase.Terrain.TerrainGenerator generator = Object.FindObjectOfType<MarsBase.Terrain.TerrainGenerator>();
            if (generator != null)
            {
                generator.GenerateTerrain();
                EditorUtility.DisplayDialog("地形生成完成", "火星地表已成功生成。", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "场景中没有找到TerrainGenerator组件。", "确定");
            }
        }

        [MenuItem("Mars Base/Help/Game Controls")]
        public static void ShowControls()
        {
            string message = "火星基地 - 操作说明\n\n" +
                "摄像机控制:\n" +
                "  WASD / 方向键 - 移动\n" +
                "  鼠标滚轮 - 缩放\n" +
                "  右键拖动 - 旋转视角\n" +
                "  中键拖动 - 平移视角\n" +
                "  Q/E - 左右旋转\n" +
                "  Shift - 加速移动\n\n" +
                "建筑操作:\n" +
                "  左键点击地面 - 放置建筑\n" +
                "  右键 / ESC - 取消\n" +
                "  R - 旋转建筑\n" +
                "  U - 升级选中建筑\n" +
                "  Delete - 拆除选中建筑\n\n" +
                "其他:\n" +
                "  空格 - 暂停/继续\n" +
                "  ESC - 取消操作";

            EditorUtility.DisplayDialog("操作说明", message, "确定");
        }
    }
}
