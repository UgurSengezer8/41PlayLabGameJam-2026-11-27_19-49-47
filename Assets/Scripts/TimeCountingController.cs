using UnityEngine;

public class TimeCountingController : MonoBehaviour
{
    float time;
    int second;
    int minute;

    public int maxCount;
    public bool stoping;
    private void Update()
    {
        if (stoping) return;
        if (maxCount>time)
        {
            time += Time.deltaTime;
        }
        else
        {
            Debug.Log("çalıştı");
            time = 0;
        }
        //Debug.Log(getMunites(time)+"."+getSecond(time));


    }
    public float getTime()
    {
        return time;
    }
    public int getMunites()
    {
        return Mathf.FloorToInt(time / 60);
    }
    public int getSecond()
    {
        return Mathf.FloorToInt(time % 60);
    }
    /*
    public int getMunites(float _time)
    {
        return Mathf.FloorToInt(_time/60);
    }
    public int getSecond(float _time)
    {
        return Mathf.FloorToInt(_time%60);
    }*/

}
