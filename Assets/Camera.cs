using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Transform backgroundSprite;
    public float smoothSpeed = 6f;
    public Vector3 offset = new Vector3(0,0,-10);
    private float limitMinX;
    private float limitMaxX;
    private float limitMinY;
    private float limitMaxY;

    void Start()
    {
        if(backgroundSprite == null) return;
        Bounds bg = backgroundSprite.GetComponent<SpriteRenderer>().bounds;
        Camera cam = GetComponent<Camera>();
        float halfW = cam.orthographicSize * cam.aspect;
        float halfH = cam.orthographicSize;
        limitMinX = bg.min.x + halfW;
        limitMaxX = bg.max.x - halfW;
        limitMinY = bg.min.y + halfH;
        limitMaxY = bg.max.y - halfH;
    }

    void LateUpdate()
    {
        Vector3 targetPos = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
        targetPos.x = Mathf.Clamp(targetPos.x, limitMinX, limitMaxX);
        targetPos.y = Mathf.Clamp(targetPos.y, limitMinY, limitMaxY);
        transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
    }
}