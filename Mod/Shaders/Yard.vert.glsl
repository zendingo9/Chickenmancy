#version 450
layout(location=0) in vec3 position; // @vertex Position required
layout(location=0) out vec2 ground;
layout(push_constant) uniform Push {mat4 modelMatrix;} draw;
layout(set=0,binding=0) uniform VertexUniforms {mat4 ViewProj;} camera;
void main(){
    vec4 p=draw.modelMatrix*vec4(position,1.);
    ground=p.xz;
    gl_Position=camera.ViewProj*p;
}
