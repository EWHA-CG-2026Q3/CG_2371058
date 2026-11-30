using UnityEngine;
using UnityEngine.Rendering;
namespace FinalProject.Environment
{
    // S25에서처럼 씬이 열려 있는 동안에만 Final의 데칼 지원 복사본을 사용한다.
    [ExecuteAlways] public sealed class FinalScenePipeline : MonoBehaviour
    {
        public RenderPipelineAsset pipeline,originalPipeline;
        void OnEnable(){if(pipeline)QualitySettings.renderPipeline=pipeline;}
        void OnDisable(){if(QualitySettings.renderPipeline==pipeline)QualitySettings.renderPipeline=originalPipeline;}
    }
}
