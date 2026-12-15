namespace EasyEnglish.App.Popup;

public interface IPopupHost
{
    bool IsPinned { get; set; }

    void ClosePopup();

    void OpenSentence(string sentence);

    void GoBack();

    void RefreshSize();
}