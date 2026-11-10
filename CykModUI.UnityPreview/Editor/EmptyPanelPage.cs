namespace CykModUI.UnityPreview
{
    // Edit this file, then choose Tools > CykModUI > 打开空面板.
    public sealed class EmptyPanelPage : UIPage
    {
        public override string Id => "CykModUI.EmptyPanel";
        public override string Title => "我的空面板";
        public override void Build(UIContainer ui)
        {
            // ui.Button("按钮", () => UnityEngine.Debug.Log("点击了"));
        }
    }
}
