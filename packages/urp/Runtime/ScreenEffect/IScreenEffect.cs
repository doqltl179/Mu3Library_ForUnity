using System;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Mu3Library.URP.ScreenEffect
{
    /// <summary>
    /// RenderPipelineManager 방식으로 렌더 패스를 주입할 때 사용하는 인터페이스.
    /// <br/> <see cref="IScreenEffectManager.RegisterEffect(IScreenEffect, Func{UnityEngine.Camera, bool})"/>로 등록하면,
    /// 매 프레임 카메라 렌더링 시 <see cref="RequestEnqueuePass"/>가 호출되어 활성 상태인 효과의 Pass가 해당 프레임에 주입됩니다.
    /// <br/> Post Processing을 켠 카메라에서만 동작합니다.
    /// <br/>
    /// <br/> <b>RenderPassEvent 주요 값 설명:</b>
    /// <br/> - <b>AfterRenderingOpaques</b>: 불투명 오브젝트 렌더링 후 (투명·포스트프로세싱 미적용 상태)
    /// <br/> - <b>AfterRenderingTransparents</b>: 투명 오브젝트까지 렌더링된 후
    /// <br/> - <b>BeforeRenderingPostProcessing</b>: URP 내장 포스트프로세싱 처리 전 (패키지 효과의 기본값)
    /// <br/> - <b>AfterRenderingPostProcessing</b>: URP 내장 포스트프로세싱 완료 후 (전체 화면 효과에 권장).
    /// 카메라 스택의 마지막이 아닌 카메라에서는 패키지의 효과가 결과를 한 번 더 복사해 다음 카메라에 넘깁니다.
    /// 직접 만든 Pass는 cameraColor만 바꾸면 여기서 결과가 사라지므로, ScreenPassBase의 BlitCameraColor로 그리세요.
    /// <br/> - <b>AfterRendering</b>: 이미지가 화면으로 나간 후. 단일 카메라나 스택의 마지막 카메라에서는
    /// 패키지의 효과가 아무것도 그리지 않고 경고를 남기므로, AfterRenderingPostProcessing을 사용하세요.
    /// </summary>
    public interface IScreenEffect : IDisposable
    {
        public Type PassType { get; }

        public bool ActiveSelf { get; }
        public bool IsDisposed { get; }



        public void RequestEnqueuePass(ScriptableRenderer renderer, ScriptableRenderContext context);

        public void SetActive(bool active);
        public void SetRenderPassEvent(RenderPassEvent renderPassEvent);
    }
}
