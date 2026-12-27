-- The top camera whose viewport holds this touch (split screen), else scene.camera
local function cameraUnder(t, scene)
    local cams = scene.cameras
    for i = #cams, 1, -1 do
        local cam = cams[i]:get(camera)
        local v = cam.viewport
        -- viewports are measured from the top left, touches from the bottom left
        local x, y = t.x / WIDTH, 1 - t.y / HEIGHT
        if x >= v.x and x <= v.x + v.z and y >= v.y and y <= v.y + v.w then
            return cam
        end
    end
    return scene.camera:get(camera)
end

function touch:worldSpace(entity, cam)
    cam = cam or cameraUnder(self, entity.scene)
    local x, y, z = cam:screenToWorld(self.x, self.y)
    return vec3(x, y, z)
end

function touch:localSpace(entity, cam)
    cam = cam or cameraUnder(self, entity.scene)
    local x, y, z = cam:screenToWorld(self.x, self.y)
    return entity:inverseTransformPoint(vec3(x, y, z))
end

function touch:hitTest(entity, cam)
    cam = cam or cameraUnder(self, entity.scene)
    local body = entity:get(physics2d.body)
    if body then
        local x, y = cam:screenToWorld(self.x, self.y)
        local hit = body.world:queryBox(x, y, 0, 0)
        return hit and hit.body == body or false
    end
    return false
end
