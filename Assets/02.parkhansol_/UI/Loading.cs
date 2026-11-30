using UnityEngine;

public class Loading : MonoBehaviour
{
    void Awake()
    {
        // 기존 FlowOverlayView 로딩 화면만 사용한다.
        var extraLayer = gameObject.name == "Layer_Loading"
            ? gameObject
            : transform.Find("Layer_Loading")?.gameObject;
        if (extraLayer != null) extraLayer.SetActive(false);
        enabled = false;
    }
}
