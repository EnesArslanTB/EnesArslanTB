clearFig(); K.wx.day = 0; K.settings.bright = 1.18; const put = window.put = (type, p, yawCam, right, ahead, yaw, clip, t, opt) => { const s = Math.sin(yawCam), c = Math.cos(yawCam), x = p[0] - s * ahead + c * right, z = p[2] - c * ahead - s * right; return stand(type, x, z, yaw, clip, t, opt); };
return 'ok';
