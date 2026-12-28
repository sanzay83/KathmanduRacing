function makeChaseView(display) {
    const renderer = new THREE.WebGLRenderer({canvas:display,antialias:false,alpha:false});
    renderer.setPixelRatio(Math.min(1.5,devicePixelRatio));
    const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(64,1,.12,470);
    scene.background=new THREE.Color(0xa9c2d0);
    scene.fog=new THREE.FogExp2(0xa9c2d0,.0032);
    const sky=new THREE.HemisphereLight(0xf7f8ee,0x949a89,2.0);
    const sun=new THREE.DirectionalLight(0xffe4bc,2.1);
    sun.position.set(-80,160,45);
    scene.add(sky,sun);
    const terrain=new Map();
    function material(color){return new THREE.MeshLambertMaterial({color,side:THREE.DoubleSide});}
    function addMesh(vertices,faces,color) {
        const shape=new THREE.BufferGeometry();
        shape.setAttribute('position',new THREE.Float32BufferAttribute(vertices,3));
        shape.setIndex(faces);shape.computeVertexNormals();
        scene.add(new THREE.Mesh(shape,material(color)));
    }
    for(const [tx,tz,heights] of WORLD[0]){
        terrain.set(tx+','+tz,heights);
        const vertices=[],faces=[];
        for(let j=0;j<33;j++)for(let i=0;i<33;i++){
            const k=j*33+i;
            vertices.push(tx*256+i*8,heights[k],-tz*256-j*8);
            if(i<32&&j<32)faces.push(k,k+1,k+33,k+1,k+34,k+33);
        }
        addMesh(vertices,faces,0x939d85);
    }
    for(const [vertices,indices] of WORLD[1]){
        const faces=[];
        for(let i=0;i<indices.length;i+=3)faces.push(indices[i],indices[i+2],indices[i+1]);
        addMesh(vertices,faces,0x697277);
    }
    const walls=[],faces=[];
    for(const [base,h,ring] of WORLD[2]){
        const n=ring.length,offset=walls.length/3;
        if(n<3)continue;
        for(const level of [base,base+h])for(const [px,pz] of ring)walls.push(px,level,-pz);
        const polygon=ring.map(p=>new THREE.Vector2(p[0],p[1]));
        const ccw=!THREE.ShapeUtils.isClockWise(polygon);
        for(const [a,b,c] of THREE.ShapeUtils.triangulateShape(polygon,[]))
            faces.push(offset+n+a,offset+n+b,offset+n+c);
        for(let a=0;a<n;a++){
            const i=offset+a,j=offset+(a+1)%n;
            if(ccw)faces.push(i,j,j+n,i,j+n,i+n);
            else faces.push(i,j+n,j,i,i+n,j+n);
        }
    }
    addMesh(walls,faces,0xaf795f);
    function floorY(px,pz){
        const tx=Math.floor(px/256),tz=Math.floor(pz/256),grid=terrain.get(tx+','+tz);
        if(!grid)return 0;
        const u=(px-tx*256)/8,v=(pz-tz*256)/8,i=Math.min(31,Math.floor(u)),j=Math.min(31,Math.floor(v));
        const a=u-i,b=v-j,k=j*33+i;
        return a+b<=1?grid[k]+a*(grid[k+1]-grid[k])+b*(grid[k+33]-grid[k]):
            grid[k+34]+(1-a)*(grid[k+33]-grid[k+34])+(1-b)*(grid[k+1]-grid[k+34]);
    }
    const car=new THREE.Group();scene.add(car);
    function part(geom,color,px,py,pz){
        const m=new THREE.Mesh(geom,material(color));m.position.set(px,py,pz);car.add(m);return m;
    }
    part(new THREE.BoxGeometry(1.56,.57,3.65),0xe57542,0,.65,0);
    part(new THREE.BoxGeometry(1.31,.50,1.74),0x344858,0,1.12,.17);
    part(new THREE.BoxGeometry(1.34,.07,1.72),0xe57542,0,1.38,.17);
    for(const dx of [-.77,.77])for(const dz of [-1.18,1.18])
        part(new THREE.CylinderGeometry(.31,.31,.20,14),0x23262a,dx,.31,dz).rotation.z=Math.PI/2;
    const marker=new THREE.Mesh(new THREE.SphereGeometry(.55,16,12),material(0xffca37));
    scene.add(marker);
    const look=new THREE.Vector3();
    return function render(px,pz,yaw,target){
        const w=display.clientWidth,h=display.clientHeight,ratio=renderer.getPixelRatio();
        if(display.width!==Math.floor(w*ratio)||display.height!==Math.floor(h*ratio)){
            renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix();
        }
        const sx=Math.sin(yaw),sz=Math.cos(yaw),y=floorY(px,pz)+.05;
        car.position.set(px,y,-pz);
        car.rotation.order='YXZ';car.rotation.y=-yaw;
        car.rotation.x=Math.atan2(floorY(px+sx,pz+sz)-floorY(px-sx,pz-sz),2);
        camera.position.set(px-6*sx,Math.max(y+3.6,floorY(px-6*sx,pz-6*sz)+1.2),-pz+6*sz);
        camera.lookAt(look.set(px+3*sx,y+1.15,-pz-3*sz));
        marker.visible=!!target;
        if(target)marker.position.set(target[0],floorY(...target)+2.2,-target[1]);
        renderer.render(scene,camera);
    };
}
