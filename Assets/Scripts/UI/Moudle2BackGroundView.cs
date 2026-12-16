using SK.Framework.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Moudle2BackGroundView : UIView
{
    public List<Sprite> sprites;
    public Image image;

    public void ChangeSprite(int index)
    {
        image.sprite = sprites[index];
    }
}
