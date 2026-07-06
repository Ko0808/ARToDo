using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class TaskPin : MonoBehaviour
{
    public TextMeshProUGUI taskText;
    public Image backgroundImage;
    private bool isCompleted = false;

    void Start()
    {
        // カメラの参照は不要になったため空欄でOKです
    }

    // ★ Update関数を丸ごと削除、または以下のようにコメントアウトします
    /*
    void Update()
    {
        // カメラの方向を向く処理を廃止
    }
    */

    // ボタンのOnClickイベントからこれを呼び出す
    public void OnCompleteTask()
    {
        if (isCompleted) return;
        StartCoroutine(CompleteRoutine());
    }

    private IEnumerator CompleteRoutine()
    {
        isCompleted = true;
        
        taskText.color = Color.gray;
        backgroundImage.color = new Color(0.2f, 0.8f, 0.2f, 0.5f);
        taskText.text = "<s>" + taskText.text + "</s>";

        yield return new WaitForSeconds(1.0f);
        gameObject.SetActive(false); 
    }
}